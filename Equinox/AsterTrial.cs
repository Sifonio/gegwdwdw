using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Equinox;

// По примеру /marshtest. Запуск из чата одиночной игры без разрушения башен.
// Учебный бой использует обычный ИИ. Зачёт победы и добычу отключает Aster.FinishRequiem.
public sealed class AsterTrial : ModCommand
{
    public override string Command => "astertest";
    public override CommandType Type => CommandType.Chat;
    public override string Description => "Тренировка с Астером в одиночной игре. /astertest [1–4] выбирает начальную фазу. /astertest 5 запускает финал на 1 ХП.";
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply("Тренировка доступна только в одиночной игре.");
            return;
        }
        int phase = 1;
        if (args.Length > 1 || (args.Length == 1 && (!int.TryParse(args[0], out phase) || phase < 1 || phase > 5)))
        {
            caller.Reply("Введи /astertest или укажи фазу от 1 до 5. Пятая запускает финал.");
            return;
        }
        Player p = caller.Player;
        if (p.dead || p.ghost || EquinoxWorld.Busy || EquinoxWorld.Pending ||
            NPC.LunarApocalypseIsUp || NPC.MoonLordCountdown > 0 || NPC.AnyNPCs(NPCID.MoonLordCore))
        {
            caller.Reply("Заверши текущий бой или событие. После падения башен используй Печать равноденствия.");
            return;
        }
        int slot = NPC.NewNPC(new EntitySource_Misc("AsterTrial"), (int)p.Center.X,
            (int)p.Center.Y - 230, ModContent.NPCType<Aster>(), Target: p.whoAmI);
        if (Aster.Find(slot) is Aster boss)
        {
            boss.PracticePhase = phase;
            caller.Reply($"Тренировка с Астером, фаза {phase}. Урон настоящий, наград и зачёта победы нет.", Color.Aquamarine);
        }
        else caller.Reply("Нет свободного места для босса. Попробуй позже.");
    }
}
