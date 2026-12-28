using Terraria.ModLoader;

namespace gegwdwdw.Content.Biomes
{
    public class AshenSurfaceBgStyle : ModSurfaceBackgroundStyle
    {
        public override void ModifyFarFades(float[] fades, float transitionSpeed)
        {
            for (int i = 0; i < fades.Length; i++)
            {
                if (i == Slot)
                {
                    fades[i] += transitionSpeed;
                    if (fades[i] > 1f)
                        fades[i] = 1f;
                }
                else
                {
                    fades[i] -= transitionSpeed;
                    if (fades[i] < 0f)
                        fades[i] = 0f;
                }
            }
        }

        public override int ChooseFarTexture()
            => BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/AshenBg_Full");

        public override int ChooseMiddleTexture()
            => BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/AshenBg_Full");

        public override int ChooseCloseTexture(ref float scale, ref double parallax, ref float a, ref float b)
        {
            scale = 0.78f;     // Широкий обзор: помещаются и дом, и арка с колоколом
            parallax = 0.35;   // Плавный горизонтальный параллакс
            a = 350f;          // Медленный вертикальный сдвиг (вместо 1800f), чтобы фон не пропадал на холмах
            b = 220f;          // Поднимаем всю сцену высоко над поверхностью
            return BackgroundTextureLoader.GetBackgroundSlot(Mod, "Backgrounds/AshenBg_Full");
        }
    }
}