using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Materials;
using gegwdwdw.Content.NPCs.Bosses.ChoirOfWhispers;

namespace gegwdwdw.Content.Items.Consumables
{
    public class CrackedMask : ModItem
    {
        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 1;
            ItemID.Sets.SortingPriorityBossSpawns[Type] = 12;
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 30;
            Item.maxStack = 20;
            Item.rare = ItemRarityID.LightRed;
            Item.useAnimation = 30;
            Item.useTime = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.consumable = false;
        }

        public override bool CanUseItem(Player player)
        {
            return !NPC.AnyNPCs(ModContent.NPCType<ChoirOfWhispers>());
        }

        public override bool? UseItem(Player player)
        {
            if (player.whoAmI == Main.myPlayer)
            {
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.25f }, player.position);
                int type = ModContent.NPCType<ChoirOfWhispers>();

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.SpawnOnPlayer(player.whoAmI, type);
                else
                    NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
            }

            return true;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<ShadowShard>(5)
                .AddIngredient(ItemID.Silk, 3)
                .AddTile(TileID.DemonAltar)
                .Register();
        }
    }
}