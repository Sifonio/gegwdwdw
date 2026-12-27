using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace gegwdwdw.MarshSpirits;

// Тестовые команды. Введи /marshtest 5 на открытом месте, чтобы сразу вызвать Стеклокрыла.
// Для релиза без тестового вызова можно убрать только этот файл из проекта и пересобрать.

// Отдельная команда для локального теста. Не влияет на прогресс мира и условия естественного появления.
public sealed class MarshTrial : ModCommand
{
    public override string Command => "marshtest";
    public override CommandType Type => CommandType.Chat;
    public override string Description => "Тест одного болотного духа в одиночной игре";
    public override string Usage => "/marshtest 1–6";
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply("Только в одиночной игре.");
            return;
        }
        if (args.Length != 1 || !int.TryParse(args[0], out int id) || id < 1 || id > 6)
        {
            caller.Reply(Usage);
            return;
        }
        Player p = caller.Player;
        // Исходная позиция в девяти тайлах перед игроком. Ниже уточняем высоту для каждого вида.
        Vector2 bottom = p.Bottom + new Vector2(144 * p.direction, 0);
        // Числа соответствуют порядку врагов в ТЗ. Естественные условия спавна здесь не требуются.
        int type = id switch
        {
            1 => ModContent.NPCType<Mossling>(),
            2 => ModContent.NPCType<Undertow>(),
            3 => ModContent.NPCType<Ringer>(),
            4 => ModContent.NPCType<Mourner>(),
            5 => ModContent.NPCType<Glasswing>(),
            _ => ModContent.NPCType<NameStealer>()
        };
        if (id == 2)
        {
            if (!Shore.Water(p.Center.X, p.Bottom.Y, 7, out var surface))
            {
                caller.Reply("Встань на мелководье с открытой водой.");
                return;
            }
            bottom = surface + new Vector2(0, 39);
        }
        else if (id == 1 || id == 4)
        {
            int h = id == 4 ? 108 : 26;
            if (!Shore.Floor(bottom.X, bottom.Y, 4, 6, out float y) ||
               !Shore.Free(new Vector2(bottom.X, y - h / 2), 36, h))
            {
                caller.Reply("Нужна ровная площадка в девяти тайлах перед тобой.");
                return;
            }
            bottom.Y = y;
        }
        else
        {
            // Моль появляется над игроком. Для остальных летающих врагов достаточно трёх тайлов.
            bottom.Y -= id == 5 ? 150 : 48;
            if (!Shore.Free(bottom - new Vector2(0, 34), 40, 68))
            {
                caller.Reply("Освободи место в воздухе перед персонажем.");
                return;
            }
        }
        // Проверяем лимит вокруг игрока и вокруг места появления, чтобы не создать третью моль.
        if (!Shore.Space(type, p.Center, id == 5 || id == 1 ? 2 : 1) ||
            !Shore.Space(type, bottom, id == 5 || id == 1 ? 2 : 1))
        {
            caller.Reply("Рядом уже достигнут лимит этого вида.");
            return;
        }
        int index = NPC.NewNPC(new EntitySource_Misc("MarshTrial"), (int)bottom.X, (int)bottom.Y, type);
        if (index < Main.maxNPCs)
            caller.Reply(Main.npc[index].FullName, Color.Aquamarine);
    }
}
