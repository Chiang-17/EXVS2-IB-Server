using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using MediatR;
using Microsoft.Extensions.Options;
using ServerInfinite.Models.Config;
using ServerInfinite.Models.Cards.Battle;
using ServerInfinite.Models.Cards.Settings;

namespace ServerInfinite.Handlers.Game;

public record SaveStageResultCommand(Request Request) : IRequest<Response>;

/// <summary>
/// Route battle stage summary (MTHD 207 / Request field 1207).
/// - Updates best clear time (min, non-zero) / best clear score (max) for stage 1..3 of the difficulty.
/// - On final_stage_clear_flag updates total best time / score.
/// - save_data_info present  -> upsert "continue" save data (current_gauge = after_gauge).
///   save_data_info absent   -> route finished or abandoned, delete save data.
/// Badge up/down is reported separately in SaveUserPlayResearchData / SaveVsmOnResult.
/// </summary>
public class SaveStageResultCommandHandler : IRequestHandler<SaveStageResultCommand, Response>
{
    private readonly ServerDbContext _context;

    private readonly ILogger<SaveStageResultCommandHandler> _logger;

    private readonly CardServerConfig _config;

    public SaveStageResultCommandHandler(ServerDbContext context, ILogger<SaveStageResultCommandHandler> logger, IOptions<CardServerConfig> options)
    {
        _context = context;
        _logger = logger;
        _config = options.Value;
    }

    public Task<Response> Handle(SaveStageResultCommand request, CancellationToken cancellationToken)
    {
        Request.SaveStageResult saveRequest = request.Request.save_stage_result;
        if (saveRequest == null || string.IsNullOrEmpty(saveRequest.SessionId))
        {
            return Task.FromResult(SuccessResponse(request));
        }
        string sessionId = saveRequest.SessionId;
        long pilotId = saveRequest.PilotId;
        var cardProfile = _context.CardProfiles.FirstOrDefault(x => x.SessionId == sessionId && (long)x.Id == pilotId);
        Request.SaveStageResult.PlayResultGroup result = saveRequest.Result;
        if (cardProfile == null || result == null)
        {
            _logger.LogWarning("SaveStageResult: card not found or empty result. PilotId={PilotId}", saveRequest.PilotId);
            return Task.FromResult(SuccessResponse(request));
        }
        _logger.LogInformation("SaveStageResult CardId={CardId} difficulty={Difficulty} stage={Stage} clear={Clear} time={Time} score={Score} gauge={Before}->{After} final={Final} total={TotalTime}/{TotalScore} save_data={HasSave}",
            cardProfile.Id, result.Difficulty, result.StageNum, result.StageClearFlag,
            result.ShouldSerializeStageClearTime() ? result.StageClearTime : 0u,
            result.ShouldSerializeStageClearScore() ? result.StageClearScore : 0u,
            result.BeforeGauge, result.AfterGauge, result.FinalStageClearFlag,
            result.TotalClearTime, result.TotalClearScore, result.save_data_info != null);

        SaveHighScore(cardProfile, result);
        SaveCounters(cardProfile, result);
        SaveContinueData(cardProfile, result);
        _context.SaveChanges();
        return Task.FromResult(SuccessResponse(request));
    }

    private void SaveHighScore(CardProfile cardProfile, Request.SaveStageResult.PlayResultGroup result)
    {
        bool hasStage = result.StageClearFlag && result.StageNum >= 1 && result.StageNum <= 3;
        bool hasTotal = result.FinalStageClearFlag && (result.ShouldSerializeTotalClearTime() || result.ShouldSerializeTotalClearScore());
        if (!hasStage && !hasTotal)
        {
            return;
        }
        int cardId = cardProfile.Id;
        uint difficulty = result.Difficulty;
        var row = _context.RouteBattleHighScoreDbSet.FirstOrDefault(x => x.CardId == cardId && x.Difficulty == difficulty);
        if (row == null)
        {
            row = new RouteBattleHighScore
            {
                CardId = cardId,
                Difficulty = difficulty
            };
            _context.RouteBattleHighScoreDbSet.Add(row);
        }
        if (hasStage)
        {
            uint time = result.ShouldSerializeStageClearTime() ? result.StageClearTime : 0u;
            uint score = result.ShouldSerializeStageClearScore() ? result.StageClearScore : result.Score;
            switch (result.StageNum)
            {
            case 1u:
                row.ClearTime1 = BestTime(row.ClearTime1, time);
                row.ClearScore1 = Math.Max(row.ClearScore1, score);
                break;
            case 2u:
                row.ClearTime2 = BestTime(row.ClearTime2, time);
                row.ClearScore2 = Math.Max(row.ClearScore2, score);
                break;
            case 3u:
                row.ClearTime3 = BestTime(row.ClearTime3, time);
                row.ClearScore3 = Math.Max(row.ClearScore3, score);
                break;
            }
        }
        if (hasTotal)
        {
            if (result.ShouldSerializeTotalClearTime())
            {
                row.TotalClearTime = BestTime(row.TotalClearTime, result.TotalClearTime);
            }
            if (result.ShouldSerializeTotalClearScore())
            {
                row.TotalClearScore = Math.Max(row.TotalClearScore, result.TotalClearScore);
            }
        }
    }

    /// <summary>
    /// 普通战 / 精英战 / BOSS 战完成次数、出场次数、通关次数。
    /// SaveStageResult 里的三个 *_win_num 是「本局累计值」：
    /// - 续关（save_data_info 存在）：把本局最大值暂存在 StageSaveData
    /// - 本局结束（save_data_info 为空）：把本局累计加到历史总数，通关则 ClearNum+1
    /// </summary>
    private void SaveCounters(CardProfile cardProfile, Request.SaveStageResult.PlayResultGroup result)
    {
        int cardId = cardProfile.Id;
        uint difficulty = result.Difficulty;
        var row = _context.RouteBattleHighScoreDbSet
            .FirstOrDefault(x => x.CardId == cardId && x.Difficulty == difficulty);
        if (row == null)
        {
            row = new RouteBattleHighScore { CardId = cardId, Difficulty = difficulty };
            _context.RouteBattleHighScoreDbSet.Add(row);
        }

        var save = _context.StageSaveDataDbSet.FirstOrDefault(x => x.CardId == cardId);
        if (result.save_data_info != null)
        {
            if (save == null)
            {
                // 新的一局开始
                row.PlayNum += 1;
                save = new StageSaveData { CardId = cardId };
                _context.StageSaveDataDbSet.Add(save);
            }

            save.NormalWinNum = Math.Max(save.NormalWinNum, result.NormalWinNum);
            save.EliteWinNum = Math.Max(save.EliteWinNum, result.EliteWinNum);
            save.BossWinNum = Math.Max(save.BossWinNum, result.BossWinNum);
            return;
        }

        // 本局结束
        row.NormalWinNum += Math.Max(save?.NormalWinNum ?? 0, result.NormalWinNum);
        row.EliteWinNum += Math.Max(save?.EliteWinNum ?? 0, result.EliteWinNum);
        row.BossWinNum += Math.Max(save?.BossWinNum ?? 0, result.BossWinNum);
        if (result.FinalStageClearFlag)
        {
            row.ClearNum += 1;
        }
    }

    private static uint BestTime(uint current, uint incoming)
    {
        if (incoming == 0)
        {
            return current;
        }
        if (current == 0)
        {
            return incoming;
        }
        return Math.Min(current, incoming);
    }

    private void SaveContinueData(CardProfile cardProfile, Request.SaveStageResult.PlayResultGroup result)
    {
        int cardId = cardProfile.Id;
        var data = _context.StageSaveDataDbSet.FirstOrDefault(x => x.CardId == cardId);
        Request.SaveStageResult.PlayResultGroup.SaveDataInfo info = result.save_data_info;
        if (info == null)
        {
            if (data != null)
            {
                _context.StageSaveDataDbSet.Remove(data);
            }
            return;
        }
        if (data == null)
        {
            data = new StageSaveData
            {
                CardId = cardId
            };
            _context.StageSaveDataDbSet.Add(data);
        }
        data.PatternId = info.PatternId;
        data.Difficulty = info.Difficulty;
        data.StageNum = info.StageNum;
        data.BossId1 = info.BossId1;
        data.BossId2 = info.ShouldSerializeBossId2() ? info.BossId2 : null;
        data.MaxGauge = info.MaxGauge;
        data.CurrentGauge = result.AfterGauge;
        data.MstMobileSuitId = result.MstMobileSuitId;
        data.CustomChipIds = string.Join(",", info.CustomChipIds ?? Array.Empty<uint>());
        data.SaveDataUrl = _config.GameConfigurations.RouteBattleConfigurations?.SaveDataUrl ?? string.Empty;
    }

    private static Response SuccessResponse(SaveStageResultCommand request)
    {
        return new Response
        {
            Type = request.Request.Type,
            RequestId = request.Request.RequestId,
            Error = Error.Success,
            save_stage_result = new Response.SaveStageResult()
        };
    }
}
