using Terraria.ModLoader;

namespace gegwdwdw;

// Основной класс урона. Внутреннее имя — Spirit, текст в подсказке задают файлы Localization.
// В коде нового оружия класс можно указать явно через Item.DamageType = Spirit.Instance.
public sealed class Spirit : DamageClass
{
    // tModLoader сам создаёт экземпляр при загрузке мода. Его используют предметы и снаряды.
    public static Spirit Instance => ModContent.GetInstance<Spirit>();

    // Наследуем общие бонусы персонажа, включая +50 п. п. к шансу крита от Фазы Эха.
    // Бонусы конкретных классов, например только к ближнему бою, сюда не попадают.
    public override StatInheritanceData GetModifierInheritance(DamageClass other)
        => other == Generic ? StatInheritanceData.Full : StatInheritanceData.None;

    // Эффекты чужих классов не должны срабатывать при призрачном попадании.
    public override bool GetEffectInheritance(DamageClass other) => false;

    // Сохраняем совместимость меча, когтей и стилета с перековкой оружия ближнего боя.
    // Этот метод влияет на префиксы, он не передаёт бонусы урона от Melee.
    public override bool GetPrefixInheritance(DamageClass other) => other == Melee;
}
