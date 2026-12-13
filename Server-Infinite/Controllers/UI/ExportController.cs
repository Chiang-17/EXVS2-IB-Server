using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServerInfinite.Models.Config;
using ServerInfinite.Persistence;

namespace ServerInfinite.Controllers.UI;

/// <summary>
/// 把单个玩家的数据导出成符合服务端规范的 SQLite 数据库文件（可直接替换 ServerInfinite.db 使用）。
/// 做法：对运行中的库做 VACUUM INTO 一致性快照，然后只保留该卡的数据，最后 VACUUM 压缩。
/// </summary>
[ApiController]
[Route("ui/portal/export")]
[ApiExplorerSettings(IgnoreApi = true)]
public class ExportController : ControllerBase
{
    private readonly ServerDbContext _context;

    private readonly CardServerConfig _config;

    public ExportController(ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _context = context;
        _config = options.Value;
    }

    /// <summary>首页据此决定是否显示「导出到本地」按钮。</summary>
    [HttpGet("enabled")]
    public IActionResult Enabled() => Ok(new { enabled = _config.EnableLocalExport });

    [HttpGet("{accessCode}/{chipId}")]
    public async Task<IActionResult> Export(string accessCode, string chipId)
    {
        if (!_config.EnableLocalExport)
        {
            return NotFound();
        }

        var card = await _context.CardProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ChipId == chipId && x.AccessCode == accessCode);

        if (card is null)
        {
            return NotFound();
        }

        var tempPath = Path.Combine(Path.GetTempPath(), $"exvs2ib-export-{Guid.NewGuid():n}.db");

        // 1) 一致性快照（含 WAL 中未落盘的数据）
        var connection = (SqliteConnection) _context.Database.GetDbConnection();
        var wasClosed = connection.State != ConnectionState.Open;
        if (wasClosed)
        {
            await connection.OpenAsync();
        }

        await using (var vacuumInto = connection.CreateCommand())
        {
            vacuumInto.CommandText = $"VACUUM INTO '{tempPath.Replace("'", "''")}'";
            await vacuumInto.ExecuteNonQueryAsync();
        }

        if (wasClosed)
        {
            await connection.CloseAsync();
        }

        // 2) 只保留该玩家的数据
        await using (var export = new SqliteConnection($"Data Source={tempPath};Pooling=False"))
        {
            await export.OpenAsync();

            // PRAGMA foreign_keys 必须在事务外设置才会生效
            await using (var pragma = export.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = OFF";
                await pragma.ExecuteNonQueryAsync();
            }

            await using var transaction = export.BeginTransaction();

            var tables = new List<string>();
            await using (var list = export.CreateCommand())
            {
                list.Transaction = transaction;
                list.CommandText = "select name from sqlite_master where type = 'table'";
                await using var reader = await list.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    tables.Add(reader.GetString(0));
                }
            }

            foreach (var table in tables)
            {
                if (table.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase)
                    || table is "__EFMigrationsHistory" or "__EFMigrationsLock")
                {
                    continue;
                }

                var columns = new List<string>();
                await using (var info = export.CreateCommand())
                {
                    info.Transaction = transaction;
                    info.CommandText = $"pragma table_info(\"{table}\")";
                    await using var reader = await info.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        columns.Add(reader.GetString(1));
                    }
                }

                string? sql = columns switch
                {
                    _ when columns.Contains("CardId") => $"DELETE FROM \"{table}\" WHERE CardId <> $cardId",
                    _ when table == "exvs2ob_card_profile" => $"DELETE FROM \"{table}\" WHERE Id <> $cardId",
                    _ when columns.Contains("LeaderCardId") => $"DELETE FROM \"{table}\" WHERE LeaderCardId <> $cardId",
                    _ when columns.Contains("OwnerCardId") => $"DELETE FROM \"{table}\" WHERE OwnerCardId <> $cardId",
                    _ => null
                };

                if (sql is null)
                {
                    continue;
                }

                await using var delete = export.CreateCommand();
                delete.Transaction = transaction;
                delete.CommandText = sql;
                delete.Parameters.AddWithValue("$cardId", card.Id);
                await delete.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }

        // 3) 压缩临时库
        await using (var compact = new SqliteConnection($"Data Source={tempPath};Pooling=False"))
        {
            await compact.OpenAsync();
            await using var vacuum = compact.CreateCommand();
            vacuum.CommandText = "VACUUM";
            await vacuum.ExecuteNonQueryAsync();
        }

        var stream = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.DeleteOnClose);

        return File(stream, "application/octet-stream", $"{card.ChipId}.db");
    }
}
