using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace gegwdwdw;

// Общая мастерская для трёх размеров часов. Рисуем один раз в память видеокарты,
// затем меняем положение и цвет спрайтов. На сервере графические объекты не создаются.
internal sealed partial class HourArt : IDisposable
{
    private static HourArt cache;
    private static HourArt Get(SpriteBatch b) => cache ??= new HourArt(b.GraphicsDevice);
    internal static void Release()
    {
        HourArt old = cache;
        cache = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }

    private readonly Texture2D dial, watch, price, shard, hand, weight, link, light, fracture;
    private static readonly Color Ink = new(25, 16, 47), Bronze = new(137, 65, 53),
        Gold = new(241, 161, 67), Pearl = new(255, 242, 170), Sea = new(55, 246, 232),
        Ruby = new(255, 49, 93);

    // Формируем альфа-совместимые текстуры для штатной отрисовки Terraria.
    private HourArt(GraphicsDevice device)
    {
        Texture2D Make(int w, int h, Func<int,int,Color> paint)
        {
            var data = new Color[w * h];
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++) data[j*w+i] = paint(i, j);
            var result = new Texture2D(device, w, h);
            result.SetData(data);
            return result;
        }

        // Циферблат за спиной, часы интерфейса и уменьшенное клеймо отрицательного эффекта.
        dial = Make(128, 128, Face);
        watch = Make(44, 48, (x, y) => Pocket(x - 21.5f, y - 25.5f, 20, false));
        price = Make(32, 32, (x, y) => Pocket(x - 15.5f, y - 16.5f, 14, true));
        // Одно звено, две стрелки разной длины из одного спрайта и подвес с огранкой.
        link = Make(8, 12, (x,y) => {
            float a = Abs(x-3.5f), b = Abs(y-5.5f);
            if (a+b > 7 || a<1.6f && b<3) return Color.Transparent;
            return a>3 || b>5 ? Bronze : x<3 || y<3 ? Pearl : Gold;
        });
        hand = Make(12, 56, (x,y) => {
            float dx = Abs(x-5.5f);
            if (y < 13) return Gem(x-5.5f, y-6, 4, 7, Color.White);
            float limit = y > 43 ? 5 - Abs(y-48)*.7f : y is 15 or 16 or 38 or 39 ? 3f : 1.6f;
            return dx>limit ? Color.Transparent : x<6 ? Pearl : Gold;
        });
        shard = Make(12, 20, (x,y) => Gem(x-5.5f, y-9.5f, 6, 10, Color.White));
        weight = Make(24, 28, (x,y) => {
            float u=x-11.5f, v=y-13.5f, r=Sqrt(u*u+v*v);
            if (r>8.5f && r<11.5f) return r>10.5f ? Bronze : u+v<0 ? Pearl : Gold;
            return Gem(u,v,8,14,Color.White);
        });
        light = Make(32,32, (x,y) => {
            float u = (x-15.5f)/16, v = (y-15.5f)/16;
            return Color.White * Pow(Max(0, 1-u*u-v*v), 3);
        });
        // Сколы стекла появляются только на последних двух секундах.
        fracture = Make(28, 44, (x,y) => {
            int k = y < 14 ? 13-y/2 : y < 23 ? 6+(y-14) : y < 31 ? 14-(y-23) : 6+(y-31)/3;
            if (y is >= 23 and < 37 && x==y-9) return Pearl*.8f;
            return x==k ? Color.White : x==k+1 ? Bronze : Color.Transparent;
        });
    }

    // Не освобождаем текстуры пользователя. Удаляем только собственную графику.
    public void Dispose()
    {
        dial.Dispose(); watch.Dispose(); price.Dispose(); shard.Dispose(); hand.Dispose();
        weight.Dispose(); link.Dispose(); light.Dispose(); fracture.Dispose();
    }

    // Положение блика зависит от грани. Нейтральная середина принимает оттенок текущей секунды.
    private static Color Gem(float x, float y, float w, float h, Color tone)
    {
        float d = Abs(x)/w + Abs(y)/h;
        if (d>1) return Color.Transparent;
        if (d>.83f) return y<0 ? Pearl : Bronze;
        if (d>.69f) return Ink;
        if (x<0 && y<0) return Color.White;
        return tone * (x<0 ? .85f : y<0 ? .68f : .45f);
    }

    // Короткое кольцо заводной головки, латунная оправа, двенадцать рисок и рубиновая трещина.
    private static Color Pocket(float x, float y, float radius, bool red)
    {
        float r = Sqrt(x*x+y*y), edge = radius-r;
        float ax = Abs(x), ay = Abs(y);
        if (!red && y<-17 && ax<6)
        {
            float d = Sqrt(x*x+(y+21)*(y+21));
            return d>5 ? Color.Transparent : d>4 ? Ink : d>2 ? Pearl : Ink;
        }
        if (red && ax+ay > 27) return Color.Transparent;
        if (ax + ay < 7 && red) return Gem(x,y,6,9,Ruby);
        if (edge < -1) return red ? new Color(51, 15, 42) : Color.Transparent;
        if (edge < .5f) return Ink;
        if (edge < 1.5f) return red ? Ruby : x+y<0 ? Pearl : Bronze;
        if (edge < 3.5f) return red ? new Color(153, 32, 61) : Gold;
        if (edge < 4.5f) return Bronze;
        if (red && Abs(x+y*.45f-(y>3?2:0))<1) return Pearl;
        if (edge < 7 && Abs(Sin(Atan2(x,y)*6))*r<5) return red ? Color.Orange : Pearl;
        if (red) return new Color(88, 14, 49);
        return new Color(27, 24, 56);
    }

    // Римские цифры набраны из трёх маленьких глифов. На холсте 128×128 они не зависят
    // от шрифтов игры, языка интерфейса или масштаба текста.
    private static readonly string[] Numerals =
        { "XII","I","II","III","IV","V","VI","VII","VIII","IX","X","XI" };
    private static bool Letter(int n, int x, int y)
    {
        string word = Numerals[n];
        int u = x + (word.Length*6-1)/2;
        if (u<0 || u>=word.Length*6 || y is < -3 or > 3) return false;
        int col = u%6;
        if (col==5) return false;
        int dx = Math.Abs(col-2);
        return word[u/6] switch
        {
            'I' => dx==0 || dx<=1 && Math.Abs(y)==3,
            'V' => dx==(3-y+1)/3,
            _ => dx==(Math.Abs(y)*2+1)/3
        };
    }

    private static Color Face(int i, int j)
    {
        float x=i-63.5f, y=j-63.5f, r=Sqrt(x*x+y*y);
        float a=Atan2(x,-y), step=PI/6;
        int n=((int)Round(a/step)+12)%12;
        float offset = Abs(Sin(a*6));
        Color rim = Sin(a*4-.8f)>.25f ? Pearl : Gold;
        if (r>62) return Color.Transparent;
        if (r>60) return offset<.18f ? Pearl : Color.Transparent;
        if (r>59) return Bronze;
        if (r>57) return offset<.35f ? Pearl : rim;
        if (r>55) return Ink*.86f;
        if (r>51 && Abs(Sin(a*30))<.38f) return offset<.12f ? Pearl : Gold*.75f;
        if (r>39 && r<53 && Letter(n, (int)Round(x-46*Sin(n*step)), (int)Round(y+46*Cos(n*step))))
            return Pearl;
        if (r>37 && r<39) return rim*.83f;
        if (r>34 && r<35) return Sea*.68f;
        if (r<35 && Abs(r-25-7*Cos(6*a))<.68f) return Gold*.58f;
        if (r<35 && Abs(r-25+7*Cos(6*a))<.68f) return Sea*.48f;
        return r<37 ? Ink*.23f : Ink*.79f;
    }
}
