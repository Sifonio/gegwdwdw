using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Gores
{
    public class AshenTreeLeaf : ModGore
    {
        public override void SetStaticDefaults()
        {
            ChildSafety.SafeGore[Type] = true;            // Работает даже при отключённой крови
            GoreID.Sets.SpecialAI[Type] = 3;              // Ванильная физика падающих листьев
            GoreID.Sets.PaintedFallingLeaf[Type] = true;  // Поддержка покраски дерева
        }

        public override void OnSpawn(Gore gore, IEntitySource source)
        {
            // Спрайтшит: 3 варианта листьев по горизонтали, 8 кадров анимации по вертикали
            gore.Frame = new SpriteFrame(3, 8)
            {
                CurrentColumn = (byte)Main.rand.Next(3),
                CurrentRow = (byte)Main.rand.Next(8)
            };
            gore.frameCounter = (byte)Main.rand.Next(8);
        }
    }
}