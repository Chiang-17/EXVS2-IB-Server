using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Models.Cards.Settings;
using ServerInfinite.Models.Config;
using ServerInfinite.Persistence;

namespace ServerInfinite.Commands.LoadCard.MobileUser;

/// <summary>
/// LoadCard.mobile_user_group.save_data_info (tag 35): route battle continue data.
///
/// 官方的 save_data_info 同时充当「本局参数」：
/// - 有续关记录时按记录下发（本机续关）
/// - 没有续关记录时，如果网页里设置了 CPU 僚机，则下发一条起始记录，
///   其中 mst_mobile_suit_id = 僚机机体（协议里没有单独的 partner 字段，玩家机体由机台本地选择）
/// </summary>
public class LoadStageSaveDataCommand : ILoadCardMobileUserCommand
{
    private readonly ServerDbContext _context;

    private readonly RouteBattleConfigurations _config;

    public LoadStageSaveDataCommand(ServerDbContext context, IOptions<CardServerConfig>? options = null)
    {
        _context = context;
        _config = options?.Value.GameConfigurations.RouteBattleConfigurations ?? new RouteBattleConfigurations();
    }

    public void Fill(CardProfile cardProfile, Response.LoadCard.MobileUserGroup mobileUserGroup)
    {
        int cardId = cardProfile.Id;
        var data = _context.StageSaveDataDbSet.FirstOrDefault(x => x.CardId == cardId);
        if (data != null)
        {
            var info = new Response.LoadCard.MobileUserGroup.SaveDataInfo
            {
                PatternId = data.PatternId,
                Difficulty = data.Difficulty,
                StageNum = data.StageNum,
                BossId1 = data.BossId1,
                MaxGauge = data.MaxGauge,
                CurrentGauge = data.CurrentGauge,
                MstMobileSuitId = data.MstMobileSuitId,
                CustomChipIds = ParseIds(data.CustomChipIds),
                SaveDataUrl = data.SaveDataUrl ?? string.Empty
            };
            if (data.BossId2.HasValue)
            {
                info.BossId2 = data.BossId2.Value;
            }
            mobileUserGroup.save_data_info = info;
            return;
        }

        if (!_config.SendStartSaveDataInfo)
        {
            return;
        }

        var setting = _context.RouteBattleSettingDbSet.AsNoTracking()
            .FirstOrDefault(x => x.CardId == cardId);
        if (setting is null || setting.PartnerMobileSuitId == 0)
        {
            return;
        }

        mobileUserGroup.save_data_info = new Response.LoadCard.MobileUserGroup.SaveDataInfo
        {
            PatternId = _config.StartPatternId,
            Difficulty = _config.StartDifficulty,
            StageNum = _config.StartStageNum,
            MaxGauge = _config.StartMaxGauge,
            CurrentGauge = _config.StartCurrentGauge,
            MstMobileSuitId = setting.PartnerMobileSuitId,
            CustomChipIds = Array.Empty<uint>(),
            SaveDataUrl = _config.SaveDataUrl
        };
    }

    internal static uint[] ParseIds(string s)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            return Array.Empty<uint>();
        }
        return s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => uint.TryParse(v, out uint n) ? (uint?)n : null)
            .Where(v => v.HasValue)
            .Select(v => v.GetValueOrDefault())
            .ToArray();
    }
}
