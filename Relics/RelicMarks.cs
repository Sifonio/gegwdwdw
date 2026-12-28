using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static gegwdwdw.RelicBalance;
using static gegwdwdw.RelicArt;

namespace gegwdwdw;

// Обычные книжные метки сохранили свои 32 кадра. Три группы по 3 уровня,
// затем три коротких росчерка по 8 кадров. Расход и исчезновение по времени различаются.
internal struct RelicMarks
{
    internal const int Width=64, Height=40, Columns=32;
    private const int Appear=8, Loop=16, FadeTicks=24;
    private Relic source, spentSource;
    private int serial, shown, spentSerial;
    private ulong changed, spentAt;

    internal void Spent(Relic id, int generation, ulong now)
    {
        spentSource=id;
        spentSerial=generation;
        spentAt=now;
        shown=0;
    }

    internal int Frame(Relic active, int generation, in RelicState.Entry entry, ulong now, out float opacity)
    {
        opacity=1;
        int style=active switch { Relic.SpiritQuill=>0, Relic.DeadDiary=>1, Relic.ErasedLedger=>2, _=>-1 };
        if (style<0) return -1;
        if (entry.Count==0)
        {
            shown=0;
            if (spentSource!=active || spentSerial!=generation || now<spentAt || now-spentAt>=16) return -1;
            return 9*Columns+style*8+(int)((now-spentAt)/2);
        }
        if (entry.Count<1 || entry.Count>Letters || entry.Generation!=generation || entry.Left<=0) return -1;
        if (source!=active || serial!=generation || shown!=entry.Count || now<changed)
        {
            source=active;
            serial=generation;
            shown=entry.Count;
            changed=now-Math.Min(now,(ulong)Math.Max(0,Memory-entry.Left));
        }

        int start=(style*Letters+shown-1)*Columns;
        if (entry.Left<=FadeTicks)
        {
            opacity=Math.Min(1f, entry.Left/15f);
            return start+Appear+Loop+(FadeTicks-entry.Left)/3;
        }
        ulong t=now-changed;
        return t<Appear*2 ? start+(int)(t/2) : start+Appear+(int)((t-Appear*2)/4%Loop);
    }
}

// Венец использует три независимых числа. Бирюзовые огни принадлежат конкретному NPC,
// золото — счётчику игрока, ход серии — реальному снаряду на этой цели.
internal static class CrownMark
{
    internal const int Width=80, Height=48, Cycle=16, Duration=LastSlash+8;
    private const int IdleFrames=Letters*(Eyes+1)*Cycle;

    // Первые 384 кадра показывают число меток и заряд игрока. В боевой ленте
    // семь камней гаснут по одному в тики 36, 41, 46, 51, 56, 61 и 66.
    internal const int ReturnTicks = 10;

    internal static int Frame(int marks, int witnesses, int age, ulong now)
    {
        if (marks<1 || marks>Letters) return -1;
        if (age>0 && age<=Duration) return IdleFrames+(marks-1)*Duration+age-1;
        int index=(marks-1)*(Eyes+1)+Math.Clamp(witnesses,0,Eyes);
        return index*Cycle+(int)(now/3%Cycle);
    }

    // Нимб впервые виден на 4-м тике. Его верхняя граница находится на 68 пикселей
    // выше центра цели. Низ венца оставляем выше неё, в том числе у коротких противников.
    internal static int Lift(int height, int age, int returnLeft)
    {
        int distance = Math.Max(0, 68 + 16 + 5 - 22 - height / 2);
        if (age > 0)
        {
            float rise = Math.Min(1f, age / 4f);
            return (int)Math.Ceiling(distance * rise * (2f - rise));
        }
        // После исчезновения нимба мягко возвращаем маску к исходной высоте.
        float t = returnLeft / (float)ReturnTicks;
        return (int)Math.Round(distance * t * t * (3f - 2f * t));
    }
}

// Состояния игрока не смешиваются. На своём экране каждый видит свои записи над целями.
public sealed partial class RelicTarget
{
    private const string BookArt=Root+"13_Shared/Marks", CrownArt=Root+"13_Shared/Tribunal";
    private RelicMarks marks;
    internal void MarkSpent(Relic source) => marks.Spent(source,generation,Main.GameUpdateCount);
    public override void SetStaticDefaults()
    {
        if (Main.dedServ) return;
        Get(BookArt); Get(BookArt+"_Glow");
        Get(CrownArt); Get(CrownArt+"_Glow");
        // Ставим маленькие атласы в очередь до первого надевания и удара.
        foreach (string part in new[] { "Fasteners", "Trinkets", "Mantles", "Collars", "Crossout" })
        {
            string key = Root + "13_Shared/" + part;
            Get(key); Get(key + "_Glow");
        }
        string halo = Folder(Relic.AbsentCrown) + "/VFX/SevenWitnesses";
        foreach (string side in new[] { "_Front", "_Back" })
        {
            Get(halo + side); Get(halo + side + "_Glow");
        }
    }

    public override void PostDraw(NPC npc, SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        if (Main.dedServ || Main.gameMenu || npc.IsABestiaryIconDummy || !npc.active ||
            (uint)npc.whoAmI>=Main.maxNPCs || (uint)Main.myPlayer>=Main.maxPlayers) return;
        Player local=Main.LocalPlayer;
        if (!local.active || local.dead || local.ghost) return;
        var owner=local.GetModPlayer<RelicPlayer>();
        Relic active=owner.BookSource;
        if (active==Relic.None || !owner.Shows(active)) return;

        ref var entry=ref owner.State.Book[npc.whoAmI];
        bool crown=active==Relic.AbsentCrown;
        int index, lift=0, w=RelicMarks.Width, h=RelicMarks.Height;
        float fade, flash=0;
        if (crown)
        {
            if (entry.Generation!=generation || entry.Left<=0 || entry.Count<=0) return;
            int age=entry.Verdict?.SeriesAge(npc,local.whoAmI) ?? 0;
            w=CrownMark.Width;
            h=CrownMark.Height;
            lift=CrownMark.Lift(npc.height,age,entry.ReturnLeft);
            index=CrownMark.Frame(entry.Count,owner.State.Witnesses,age,Main.GameUpdateCount);
            fade=Math.Min(1f,entry.Left/18f);
            // Даже при трёх метках новое попадание обновляет память. Вспыхивает только
            // подсветка, кинокадр семи ударов не сбрасывается и не пропускает следующий взмах.
            flash=Math.Clamp(1f-(Memory-entry.Left)/9f,0f,1f);
            if (SlashAt(age)) flash=1;
        }
        else index=marks.Frame(active,generation,in entry,Main.GameUpdateCount,out fade);
        if (index<0) return;
        string path=crown?CrownArt:BookArt;
        Texture2D ink=Get(path);
        if (ink==null) return;
        // При сходе со ступеньки графическая поправка NPC не должна затянуть венец в нимб.
        float offset = lift > 0 ? Math.Min(0, npc.gfxOffY) : npc.gfxOffY;
        Vector2 anchor=(npc.Top-screenPos+new Vector2(0,offset-22-lift)).Floor();
        Rectangle cell=RelicArt.Frame(ink,w,h,index);
        Vector2 origin=new(w/2,h/2);
        bool waiting=!crown && entry.Count==Letters && owner.State.CrossoutLock>0;
        Color tint=waiting ? new Color(161,168,205) : Color.White;
        batch.Draw(ink,anchor,cell,tint*fade,0f,origin,1f,SpriteEffects.None,0f);
        if (waiting) return;
        Texture2D glow=Get(path+"_Glow");
        if (glow==null) return;
        // Короткое эхо камней отчётливо видно и на светлом фоне.
        if (flash>0)
            batch.Draw(glow,anchor,cell,new Color(94,213,225,0)*(flash*.7f),0f,origin,1f+.12f*flash,SpriteEffects.None,0f);
        batch.Draw(glow,anchor,cell,new Color(96,96,96,0)*(fade+flash),0f,origin,1f,SpriteEffects.None,0f);
    }
}
