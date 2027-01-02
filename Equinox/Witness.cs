using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

public sealed partial class Aster
{
    internal static Aster Find(int slot) => (uint)slot < Main.maxNPCs && Main.npc[slot].active
        ? Main.npc[slot].ModNPC as Aster : null;

    // Запрет существует только возле живой пары, пока длится солнечная атака.
    // Нет сохраняемого дебаффа, который мог бы пережить отмену атаки или выход.
    internal static bool SunAt(Player player)
    {
        if (!player.active || player.dead || player.ghost || (!Main.dedServ && Main.gameMenu)) return false;
        int n = Terraria.NPC.FindFirstNPC(ModContent.NPCType<Aster>());
        return Find(n) is Aster boss && boss.Grounding && player.Distance(boss.NPC.Center) <= Reach;
    }
}

public sealed class Witness : ModNPC
{
    internal Aster Owner => Aster.Find((int)NPC.ai[0]);
    public override string Texture => $"{Mod.Name}/Equinox/Art/Witness";

    public override void SetDefaults()
    {
        NPC.width = 90;
        NPC.height = 82;
        NPC.aiStyle = -1;
        NPC.lifeMax = EyeHealth;
        NPC.defense = 36;
        NPC.damage = 0;
        NPC.noGravity = NPC.noTileCollide = true;
        NPC.knockBackResist = 0;
        NPC.dontCountMe = true;
        NPC.lavaImmune = true;
        NPC.netAlways = true;
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;
        NPC.HitSound = SoundID.NPCHit5 with { Volume = .29f, Pitch = -.59f };
        NPC.DeathSound = SoundID.Item27 with { Volume = .52f, Pitch = -.27f };
    }

    public override void SetBestiary(BestiaryDatabase db, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement($"Mods.{Mod.Name}.Equinox.WitnessLore"));
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = (int)(NPC.lifeMax * .76f * balance * bossAdjustment);

    // Сущий — часть боя. Его гибель открывает третью фазу без отдельного лута.
    // Владелец видит освободившийся слот NPC на следующем тике.
    public override bool PreKill() => false;
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override void AI()
    {
        Aster owner = Owner;
        if (owner == null || owner.Act == Move.Exit || owner.Eye != NPC)
        {
            // При подключении клиента пакеты двух NPC могут прийти в разном порядке.
            NPC.dontTakeDamage = true;
            NPC.chaseable = false;
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.active = false;
                NPC.netUpdate = true;
            }
            return;
        }
        NPC.timeLeft = 600;
        // Вне обряда щит закрыт даже для самонаводящихся атак и прислужников.
        NPC.dontTakeDamage = !owner.Exposed;
        NPC.chaseable = owner.Exposed;
        int t = owner.Tick;
        float sway = 8f * System.MathF.Sin(.046f * t);
        Vector2 offset = owner.Act switch
        {
            Move.Rite => new Vector2(0, 164 + sway),
            Move.Gaze => new Vector2(-285 * owner.Flank, -52),
            Move.Sun => new Vector2(-464 * owner.Flank, -14),
            Move.Ascend => new Vector2(233, -33 + sway),
            _ => new Vector2(207 * owner.Side, -98 + sway)
        };
        bool hold = owner.Act == Move.Gaze && t >= GazeFire - 2;
        float speed = owner.Act is Move.Sun or Move.Gaze ? 29f : 21f;
        NPC.velocity = hold ? Vector2.Zero : Steer(owner.NPC.Center + offset - NPC.Center, NPC.velocity, speed);
        if (!Main.dedServ) Lighting.AddLight(NPC.Center, .78f, .52f, .18f);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.IsABestiaryIconDummy) return true;
        if (Owner is Aster boss && boss.Eye == NPC)
            SkyArt.DrawEye(spriteBatch, NPC.Center - screenPos, boss);
        return false;
    }
}
