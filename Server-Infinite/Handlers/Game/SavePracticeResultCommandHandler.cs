using MediatR;
using ServerInfinite.Models.Config;
using ServerInfinite.Models.Portal;
using Microsoft.Extensions.Options;
using ServerInfinite.Common.Telemetry;
using nue.protocol.exvs;
using ServerInfinite.Commands.Common;
using ServerInfinite.Commands.SaveBattle;
using ServerInfinite.Commands.SaveBattle.Common;
using ServerInfinite.Mapper.Context;
using ServerInfinite.Persistence;

namespace ServerInfinite.Handlers.Game;

public record SavePracticeResultCommand(Request Request) : IRequest<Response>;

public class SavePracticeResultCommandHandler : IRequestHandler<SavePracticeResultCommand, Response>
{
    private readonly ServerDbContext _context;
    private readonly CardServerConfig _config;

    public SavePracticeResultCommandHandler(ServerDbContext context, IOptions<CardServerConfig> options)
    {
        _context = context;
        _config = options.Value;
    }

    public Task<Response> Handle(SavePracticeResultCommand request, CancellationToken cancellationToken)
    {
        var saveRequest = request.Request.save_practice_result;
        var cardProfile = _context.CardProfiles
            .FirstOrDefault(x => x.SessionId == saveRequest.SessionId && x.Id == saveRequest.PilotId);

        if (cardProfile == null)
        {
            return Task.FromResult(SuccessResponse(request));
        }

        var playResultGroup = saveRequest.Result;
        var battleResultContext = playResultGroup.ToBattleResultContext();

        var saveBattleDataCommands = new List<ISaveBattleDataCommand>
        {
            new SavePlayerLevelCommand(_context),
            new SaveNaviCommand(_context, _config.NaviFamiliarityBoost),
            new SaveMobileSuitMasteryCommand(_context),
        };

        // 经验/亲密度埋点（练习模式）
        ExpTelemetry.Write(
            cardProfile.Id,
            "practice",
            "practice",
            battleResultContext.CommonDomain.IsWin,
            battleResultContext.BattleStatisticDomain.Score,
            battleResultContext.BattleStatisticDomain.ScoreRank,
            battleResultContext.BattleStatisticDomain.ElapsedSeconds,
            battleResultContext.BattleStatisticDomain.TotalGivenDamage,
            battleResultContext.BattleStatisticDomain.TotalTakenDamage,
            battleResultContext.BattleStatisticDomain.ComboGivenDamage,
            battleResultContext.PlayerLevelDomain.LevelIdBefore,
            battleResultContext.PlayerLevelDomain.LevelIdAfter,
            battleResultContext.PlayerLevelDomain.LevelIdAfter,
            battleResultContext.PlayerLevelDomain.ExpIncrement,
            0,
            0,
            battleResultContext.NaviDomain.GuestNavId,
            battleResultContext.NaviDomain.GuestNavFamiliarityIncrement,
            battleResultContext.NaviDomain.BattleNavId,
            battleResultContext.NaviDomain.BattleNavFamiliarityIncrement,
            0);

        saveBattleDataCommands.ForEach(command => command.Save(cardProfile, battleResultContext));
        new SaveQuickStartSettingCommand(_context).Save(cardProfile, playResultGroup.QuickStartInfo);

        SavePracticeRecord(cardProfile.Id, playResultGroup);

        _context.SaveChanges();

        return Task.FromResult(SuccessResponse(request));
    }

    /// <summary>
    /// 落库プラクティス（練習モード）结算：场景最高分 + 总最高分 / 通关次数 / 全 S 次数。
    /// 字段来自游戏 save_practice_result（scene_seq / scene_difficulty / scene_score / course_score /
    /// course_clear_flag / all_s_flag），对应官方战绩页的「プラクティスモード戦績」与「各シーン戦績」。
    /// </summary>
    private void SavePracticeRecord(int cardId, nue.protocol.exvs.Request.SavePracticeResult.PlayResultGroup result)
    {
        var now = DateTime.Now;

        var scene = _context.PracticeSceneRecordDbSet.FirstOrDefault(x =>
            x.CardId == cardId &&
            x.SceneSeq == result.SceneSeq &&
            x.SceneDifficulty == result.SceneDifficulty);

        if (scene is null)
        {
            scene = new PracticeSceneRecord
            {
                CardId = cardId,
                SceneSeq = result.SceneSeq,
                SceneDifficulty = result.SceneDifficulty
            };
            _context.PracticeSceneRecordDbSet.Add(scene);
        }

        if (result.SceneScore > scene.BestScore)
        {
            scene.BestScore = result.SceneScore;
        }

        scene.PlayCount++;
        if (result.PlayedAt > 0)
        {
            scene.LastPlayedAt = result.PlayedAt;
        }

        scene.UpdateTime = now;

        var summary = _context.PracticeSummaryRecordDbSet.FirstOrDefault(x => x.CardId == cardId);
        if (summary is null)
        {
            summary = new PracticeSummaryRecord { CardId = cardId };
            _context.PracticeSummaryRecordDbSet.Add(summary);
        }

        if (result.CourseScore > summary.TotalHighScore)
        {
            summary.TotalHighScore = result.CourseScore;
        }

        if (result.CourseClearFlag)
        {
            summary.ClearCount++;
        }

        if (result.AllSFlag)
        {
            summary.AllSClearCount++;
        }

        summary.UpdateTime = now;
    }

    private static Response SuccessResponse(SavePracticeResultCommand request) =>
        new()
        {
            Type = request.Request.Type,
            RequestId = request.Request.RequestId,
            Error = Error.Success,
            save_practice_result = new Response.SavePracticeResult()
        };
}
