// ============================================================
// 新卡组执行器模板（复制这个文件改名就能用）
// ------------------------------------------------------------
// 为什么需要它：WindBot 的每次决策都要有人回答（召唤谁、选哪张、
// 发不发效果）。没有执行器时只会走 DefaultExecutor 的通用逻辑，
// 结果通常是本家检索不发、素材乱选、额外区乱放。
//
// 用法：
//   1. 复制成 Game/AI/Executors/YourDeckExecutor.cs
//   2. 改类名、Deck 标记里的两个名字
//   3. 把 CardId 换成你卡组的关键卡（卡名 + 密码）
//   4. 编译：dotnet build WindBot.csproj -c Release
//   5. 放一份 Decks/AI_YourDeck.ydk，Deck 标记第二个参数要和它对上
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;
using WindBot;
using WindBot.Game;
using WindBot.Game.AI;

namespace WindBot.Game.AI.Executors
{
    // 第一个参数：卡组名（要和 bots.json / ydk 里的名字对得上）
    // 第二个参数：AI 用的角色名（随便取，别和别的执行器重名）
    [Deck("YourDeck", "AI_YourDeck")]
    public class YourDeckExecutor : DefaultExecutor
    {
        /// <summary>
        /// 卡组里会用到的卡：卡名 + 密码（密码从 cards.cdb / ygocdb 查）。
        /// 用 const 方便在下面按 Id 判断。
        /// </summary>
        public class CardId
        {
            public const int BossMonster = 0;      // 终端
            public const int StarterMonster = 0;   // 起手
            public const int SearcherSpell = 0;    // 检索
            // 手坑（每套牌都要有，不然前期扛不住）
            public const int AshBlossom = 14558127;
            public const int MaxxC = 23434538;
        }

        public YourDeckExecutor(GameAI ai, Duel duel)
            : base(ai, duel)
        {
            // 这里可以「预置」一些必发的操作，按顺序加：
            // AddExecutor(ExecutorType.Activate, CardId.SearcherSpell, SpellFunc);
            // 不加也行，全交给下面的回调判断。
        }

        /// <summary>
        /// 选卡：检索、回收、cost、素材都在这里。
        /// 返回 null 表示「我不决定」，交给通用逻辑。
        /// </summary>
        public override IList<ClientCard> OnSelectCard(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)
        {
            // 检索类：优先本家关键卡
            // var want = cards.FirstOrDefault(c => c.Id == CardId.SearcherSpell);
            // if (want != null) return new List<ClientCard> { want };

            // 素材类：别解放核心怪
            // if (hint == HintType.Summon && max == 1)
            // {
            //     var pick = cards.Where(c => c.Id != CardId.BossMonster).OrderBy(c => c.Attack).FirstOrDefault();
            //     if (pick != null) return new List<ClientCard> { pick };
            // }

            return null;   // 拿不准就交回默认逻辑
        }

        /// <summary>
        /// 同一张卡有多个效果可选时走这里（发动时选第几个）。
        /// </summary>
        public override int OnSelectOption(IList<int> options)
        {
            // 例：检索优先于回收 → return options[0];
            return -1;     // -1 = 交给默认
        }

        /// <summary>
        /// 选站位/表示形式：想主动进攻就选攻击。
        /// </summary>
        public override CardPosition OnSelectPosition(int cardId, IList<CardPosition> positions)
        {
            return 0;      // 0 = 交给默认
        }

        /// <summary>
        /// 攻击目标：默认逻辑容易踩坑（打过去被反杀），可以自己挑。
        /// </summary>
        public override BattlePhaseAction OnSelectAttackTarget(ClientCard attacker, IList<ClientCard> defenders)
        {
            return null;   // 交给默认
        }
    }
}
