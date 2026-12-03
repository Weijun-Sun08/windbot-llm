using System;
using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;
using WindBot;
using WindBot.Game;
using WindBot.Game.AI;

namespace WindBot.Game.AI.Executors
{
    // 2026-11-28：小蓝用的「星辰 / 半龙女仆」混合卡组（原先是空壳，只注册卡组名）。
    // 说明：这版 windbot 是按「整套卡组」实现执行器的，没有单卡脚本；
    // 之前这套卡组没有执行器，会回退到默认执行器，效果基本发不出来。
    // 这里先做到「所有卡都能进选项」，具体发不发交给 LLMBrain 判断；
    // 之后再按需要加针对爪龙等关键卡的专用逻辑。
    [Deck("DracotailMaid", "AI_DracotailMaid")]
    public class DracotailMaidExecutor : DefaultExecutor
    {
        public class CardId
        {
            // 怪兽
            public const int StrikerDragon = 73539069;      // 主动撞针龙
            public const int ParlorMaid = 88453933;         // 半龙女仆·客厅龙女
            public const int ChamberMaid = 32600024;        // 半龙女仆·寝室龙女
            public const int NurseMaid = 15848542;          // 半龙女仆·天风龙女
            public const int NightMaid = 12163590;          // 半龙女仆·星夜龙女
            public const int MaxxC = 23434538;              // 增殖的G
            public const int AshBlossom = 14558127;         // 灰流丽
            public const int EffectVeiler = 97268402;       // 效果遮蒙者
            public const int LockBird = 94145021;           // 小丑与锁鸟
            public const int Orbital = 24361622;            // 天球之圣刻印
            public const int Cancer = 75003700;             // 星辰枪手 巨蟹魔
            public const int Aquarius = 1498449;            // 星辰炮手 宝瓶魔
            public const int Scorpio = 7375867;             // 星辰龙 天蝎龙
            public const int Capricorn = 44482554;          // 星辰龙 摩羯龙
            public const int Leo = 70871153;                // 星辰龙 狮子龙
            public const int Jellyfish = 84192580;          // 欢聚友伴·抖抖海月水母
            public const int AlbazDragon = 33854624;        // 深渊之兽 玛格巨龙
            public const int Ecclesia = 78397661;           // 黑龙之艾克莉西娅

            // 同调 / 融合
            public const int ChaosDragon = 19652159;        // 光与暗之龙王
            public const int HouseMaid = 41232647;          // 半龙女仆·龙女管家
            public const int SheouMaid = 24799107;          // 半龙女仆·耀光龙女
            public const int ChamberDragon = 48658295;      // 半龙女仆·贴身龙女
            public const int SacredKnight = 89851827;       // 圣秘之龙骑士
            public const int ForbiddenMaid = 70538272;      // 妖龙之禁姬
            public const int StarMagician = 79755671;       // 星辰法宫 狮子宝瓶龙魔
            public const int ClawDragon = 33760966;         // 星辰爪龙 巨蟹摩羯龙魔
            public const int AlbazFusion = 87746184;        // 烙印龙 白界龙
            public const int VoidDragon = 72578374;         // 空隙之原星龙

            // 魔法 / 陷阱
            public const int MaidRite = 40110009;           // 半龙女仆的更衣
            public const int MaidHospitality = 78231355;    // 半龙女仆的盛情
            public const int MaidTidy = 57416183;           // 半龙女仆的整理
            public const int StarRoar = 5431722;            // 星辰的吼炎
            public const int StarHorn = 69932023;           // 星辰的裂角
            public const int Rahu = 32548318;               // 罗睺星辰
            public const int Ketu = 6153210;                // 计都星辰
            public const int BrandedInWhite = 30271097;     // 落胤与圣女
        }

        public DracotailMaidExecutor(GameAI ai, Duel duel)
            : base(ai, duel)
        {
            // 通用：任何卡都可以尝试发动（发不发由 LLMBrain 决定）
            AddExecutor(ExecutorType.SpSummon);
            // 爪龙：回收优先拿自己墓地的星辰怪兽（2026-11-28 主人要求）
            AddExecutor(ExecutorType.Activate, CardId.ClawDragon, ClawDragonEffect);
            AddExecutor(ExecutorType.Activate, DefaultDontChainMyself);
            AddExecutor(ExecutorType.SummonOrSet, DefaultMonsterSummon);
            AddExecutor(ExecutorType.Repos, DefaultMonsterRepos);
            AddExecutor(ExecutorType.SpellSet);
        }


        // ---- 爪龙：①回收时优先自己墓地的星辰怪兽；②墓地特招 ----

        // 回收优先级：炮手 > 枪手 > 天蝎 > 其它星辰（2026-11-28 主人指定）
        private static int StarPickOrder(ClientCard c)
        {
            if (c == null) return -1;
            if (c.Id == CardId.Aquarius) return 3;   // 星辰炮手 宝瓶魔
            if (c.Id == CardId.Cancer) return 2;     // 星辰枪手 巨蟹魔
            if (c.Id == CardId.Scorpio) return 1;    // 星辰龙 天蝎龙
            if (c.Name != null && c.Name.Contains("星辰")) return 0;
            return -1;
        }

        private bool _preferOwnGraveStar;

        private bool ClawDragonEffect()
        {
            // 自己墓地的「星辰」怪兽
            List<ClientCard> stars = Duel.Fields[0].Graveyard
                .Where(c => StarPickOrder(c) >= 0)
                .OrderByDescending(StarPickOrder)
                .ThenByDescending(c => c.Attack)
                .ToList();
            if (stars.Count > 0)
            {
                _preferOwnGraveStar = true;
                AI.SelectCard(stars[0]);
                return true;
            }
            // 墓地没有星辰时，退一步找「半龙女仆」4 星以下的怪（2026-11-28 主人要求）
            List<ClientCard> maids = Duel.Fields[0].Graveyard
                .Where(c => c != null && c.Name != null && c.Name.Contains("半龙女仆") && c.Level <= 4)
                .OrderByDescending(c => c.Attack)
                .ToList();
            if (maids.Count > 0)
            {
                _preferOwnGraveStar = true;
                AI.SelectCard(maids[0]);
                return true;
            }
            // 再退一步：选对面最麻烦的怪
            ClientCard enemy = Util.GetProblematicEnemyMonster(0, true);
            if (enemy != null)
            {
                AI.SelectCard(enemy);
                return true;
            }
            _preferOwnGraveStar = false;
            return true;
        }

        // 选项/目标选择：尽量挑「对自己有利」的那一边
        public override IList<ClientCard> OnSelectCard(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)
        {
            if (cards == null || cards.Count == 0)
                return null;

            List<ClientCard> list = new List<ClientCard>();

            // 爪龙的回收：优先自己墓地的星辰怪兽
            if (_preferOwnGraveStar)
            {
                _preferOwnGraveStar = false;
                var ownStars = cards.Where(c => c.Controller == 0 && c.Location == CardLocation.Grave
                                                && StarPickOrder(c) >= 0)
                                    .OrderByDescending(StarPickOrder)
                                    .ThenByDescending(c => c.Attack).ToList();
                if (ownStars.Count > 0)
                {
                    for (int i = 0; i < max && i < ownStars.Count; i++)
                        list.Add(ownStars[i]);
                    return list;
                }
                var ownMaids = cards.Where(c => c.Controller == 0 && c.Location == CardLocation.Grave
                                                && c.Name != null && c.Name.Contains("半龙女仆") && c.Level <= 4)
                                    .OrderByDescending(c => c.Attack).ToList();
                if (ownMaids.Count > 0)
                {
                    for (int i = 0; i < max && i < ownMaids.Count; i++)
                        list.Add(ownMaids[i]);
                    return list;
                }
            }
            // 需要选对手场上的卡（破坏/弹回/无效）→ 优先最高攻
            var enemy = cards.Where(c => c.Controller != 0 && c.Location == CardLocation.MonsterZone)
                             .OrderByDescending(c => c.Attack).ToList();
            if (enemy.Count > 0 && min <= enemy.Count)
            {
                for (int i = 0; i < max && i < enemy.Count; i++)
                    list.Add(enemy[i]);
                return list;
            }
            // 选自己的卡（送墓/解放做素材）→ 优先最低攻的小怪
            var mine = cards.Where(c => c.Controller == 0).OrderBy(c => c.Attack).ToList();
            if (mine.Count > 0)
            {
                for (int i = 0; i < max && i < mine.Count; i++)
                    list.Add(mine[i]);
                return list;
            }
            for (int i = 0; i < max && i < cards.Count; i++)
                list.Add(cards[i]);
            return list;
        }

        public override int OnSelectOption(IList<int> options)
        {
            if (options == null || options.Count == 0)
                return 0;
            return Program.Rand.Next(options.Count);
        }
    }
}
