using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw;

// Имя тайла получается из имени предмета добавлением Tile. Оба PNG независимы.
public abstract class AshFurnitureItem : ModItem
{
    public override string Texture => $"{Mod.Name}/AshenWood/Items/{Name}";
    public override void SetStaticDefaults() =>
        Item.ResearchUnlockCount = this is AshenWoodPlatform ? 200 : 1;

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Mod.Find<ModTile>(Name + "Tile").Type);
        Item.width = Item.height = 20;
        Item.value = this is AshenWoodPlatform ? 0 : Item.sellPrice(copper: 30);
    }
}

public sealed class AshenWoodBathtub : AshFurnitureItem { }
public sealed class AshenWoodBed : AshFurnitureItem { }
public sealed class AshenWoodBookcase : AshFurnitureItem { }
public sealed class AshenWoodChest : AshFurnitureItem { }
public sealed class AshenWoodDresser : AshFurnitureItem { }
public sealed class AshenWoodClock : AshFurnitureItem { }
public sealed class AshenWoodDoor : AshFurnitureItem { }
public sealed class AshenWoodChair : AshFurnitureItem { }
public sealed class AshenWoodSofa : AshFurnitureItem { }
public sealed class AshenWoodPiano : AshFurnitureItem { }
public sealed class AshenWoodSink : AshFurnitureItem { }
public sealed class AshenWoodToilet : AshFurnitureItem { }
public sealed class AshenWoodTable : AshFurnitureItem { }
public sealed class AshenWoodWorkBench : AshFurnitureItem { }
public sealed class AshenWoodPlatform : AshFurnitureItem { }
public sealed class AshenWoodCandle : AshFurnitureItem { }
public sealed class AshenWoodCandelabra : AshFurnitureItem { }
public sealed class AshenWoodChandelier : AshFurnitureItem { }
public sealed class AshenWoodLamp : AshFurnitureItem { }
public sealed class AshenWoodLantern : AshFurnitureItem { }

// Цены крафта всего комплекта собраны здесь. Железо можно заменить свинцом.
public sealed class AshFurnitureRecipes : ModSystem
{
    public override void AddRecipes()
    {
        int timber = AshMaterial.Resolve(Mod);
        Recipe Make<T>(int cost, int station = TileID.WorkBenches, int count = 1) where T : ModItem
        {
            var r = Recipe.Create(ModContent.ItemType<T>(), count).AddIngredient(timber, cost);
            if (station >= 0) r.AddTile(station);
            return r;
        }

        // Вручную. Две платформы можно собрать обратно в один блок.
        Make<AshenWoodWorkBench>(10, -1).Register();
        Make<AshenWoodPlatform>(1, -1, 2).Register();
        Recipe.Create(timber).AddIngredient<AshenWoodPlatform>(2).Register();

        // Верстак.
        Make<AshenWoodDoor>(6).Register();
        Make<AshenWoodChair>(4).Register();
        Make<AshenWoodTable>(8).Register();
        Make<AshenWoodChest>(8).AddRecipeGroup(RecipeGroupID.IronBar, 2).Register();
        Make<AshenWoodSink>(6).AddIngredient(ItemID.WaterBucket).Register();
        Make<AshenWoodCandle>(4).AddIngredient(ItemID.Torch).Register();
        Make<AshenWoodCandelabra>(5).AddIngredient(ItemID.Torch, 3).Register();
        Make<AshenWoodLamp>(3).AddIngredient(ItemID.Torch).Register();

        // Лесопилка и наковальня.
        Make<AshenWoodBed>(15, TileID.Sawmill).AddIngredient(ItemID.Silk, 5).Register();
        Make<AshenWoodSofa>(5, TileID.Sawmill).AddIngredient(ItemID.Silk, 2).Register();
        Make<AshenWoodDresser>(16, TileID.Sawmill).Register();
        Make<AshenWoodBookcase>(20, TileID.Sawmill).AddIngredient(ItemID.Book, 10).Register();
        Make<AshenWoodClock>(10, TileID.Sawmill).AddRecipeGroup(RecipeGroupID.IronBar, 3)
            .AddIngredient(ItemID.Glass, 6).Register();
        Make<AshenWoodPiano>(15, TileID.Sawmill).AddIngredient(ItemID.Bone, 4)
            .AddIngredient(ItemID.Book).Register();
        Make<AshenWoodBathtub>(14, TileID.Sawmill).Register();
        Make<AshenWoodToilet>(6, TileID.Sawmill).Register();
        Make<AshenWoodLantern>(6, TileID.Sawmill).AddIngredient(ItemID.Torch).Register();
        Make<AshenWoodChandelier>(4, TileID.Anvils).AddIngredient(ItemID.Chain)
            .AddIngredient(ItemID.Torch, 3).Register();
    }
}
