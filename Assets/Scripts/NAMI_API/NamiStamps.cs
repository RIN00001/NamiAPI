using UnityEngine;

/// <summary>Small, reusable pixel stamps. All outlines are one pixel wide at source resolution.</summary>
internal static class NamiStamps
{
    internal enum Icon { Book, Page, Chat, Chart, Plant, Sun, Meal, Lens, Warning, Mail, Clock, Calendar, Map, Home, Star, Drop, List, Bolt, Check }
    static readonly Sprite[] cache = new Sprite[(int)Icon.Check + 1];
    const int size = 16;
    internal static Sprite Get(Icon icon)
    {
        if (cache[(int)icon] != null) return cache[(int)icon];
        var pixels = new Color32[size * size];
        Color32 ink = new Color32(38, 36, 61, 255), paper = new Color32(255, 244, 207, 255),
            blue = new Color32(71, 129, 208, 255), mist = new Color32(133, 231, 237, 255),
            teal = new Color32(37, 167, 149, 255), leaf = new Color32(150, 220, 93, 255),
            coral = new Color32(234, 94, 71, 255), gold = new Color32(255, 186, 58, 255);

        void R(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) pixels[(size - 1 - j) * size + i] = c;
        }

        switch (icon)
        {
            case Icon.Book:
                R(2, 3, 12, 10, blue); R(3, 2, 10, 9, paper);
                R(7, 2, 2, 11, ink); R(2, 12, 12, 1, mist);
                for (int y = 4; y < 10; y += 2) { R(4, y, 2, 1, blue); R(10, y, 2, 1, blue); }
                break;
            case Icon.Page: case Icon.List:
                R(4, 2, 9, 12, blue); R(3, 1, 9, 12, paper); R(4, 3, 7, 2, coral);
                for (int y = 6; y < 12; y += 2)
                {
                    R(4, y, 1, 1, teal); R(icon == Icon.Page ? 4 : 6, y, icon == Icon.Page ? 7 : 5, 1, ink);
                }
                break;
            case Icon.Chat:
                R(1, 5, 14, 5, teal); R(2, 4, 12, 7, mist); R(3, 3, 10, 9, mist);
                R(4, 11, 3, 2, teal); R(4, 13, 1, 1, teal);
                for (int x = 4; x < 13; x += 3) R(x, 7, 2, 2, ink);
                break;
            case Icon.Chart:
                R(2, 8, 3, 5, coral); R(6, 5, 3, 8, gold); R(10, 2, 3, 11, teal);
                R(10, 2, 3, 2, leaf); R(1, 13, 13, 1, ink);
                break;
            case Icon.Plant:
                R(7, 4, 2, 8, teal); R(3, 4, 4, 4, leaf); R(2, 4, 2, 2, teal); R(5, 7, 3, 2, teal);
                R(9, 3, 4, 4, teal); R(11, 2, 3, 3, leaf); R(4, 10, 8, 2, gold); R(5, 12, 6, 2, coral);
                break;
            case Icon.Sun:
                R(1, 7, 14, 2, coral); R(7, 1, 2, 14, coral);
                foreach (int x in new[] { 3, 11 }) { R(x, 3, 2, 2, coral); R(x, 11, 2, 2, coral); }
                R(5, 4, 6, 8, gold); R(4, 5, 8, 6, gold); R(6, 5, 2, 2, paper);
                break;
            case Icon.Meal:
                R(2, 7, 12, 3, paper); R(3, 10, 10, 2, blue); R(5, 12, 6, 1, mist); R(1, 7, 14, 1, coral);
                for (int x = 4; x <= 10; x += 3) { R(x, 3, 1, 2, gold); R(x + 1, 5, 1, 1, gold); }
                break;
            case Icon.Lens:
                for (int i=0;i<5;i++) R(8+i, 8+i, 2, 2, coral);
                R(2, 4, 10, 6, blue); R(4, 2, 6, 10, blue);
                R(3, 5, 8, 4, mist); R(5, 3, 4, 8, mist); R(5, 4, 2, 2, paper);
                break;
            case Icon.Warning:
                for (int i = 0; i < 6; i++) R(7-i, 2+i*2, 2+i*2, 2, gold);
                R(7, 5, 2, 5, ink); R(7, 11, 2, 2, ink);
                break;
            case Icon.Mail:
                R(1, 4, 14, 9, paper); R(1, 11, 14, 2, gold);
                for (int x = 0; x < 7; x++) { R(1+x, 4+x/2, 1, 1, ink); R(14-x, 4+x/2, 1, 1, ink); }
                R(6, 7, 4, 3, coral); break;
            case Icon.Clock:
                R(2, 4, 12, 8, coral); R(4, 2, 8, 12, coral);
                R(3, 5, 10, 6, paper); R(5, 3, 6, 10, paper);
                R(7, 5, 2, 4, ink); R(8, 8, 3, 1, ink); break;
            case Icon.Calendar:
                R(2, 3, 12, 11, paper); R(2, 3, 12, 3, coral); R(4, 2, 2, 2, ink); R(10, 2, 2, 2, ink);
                for (int x=4; x<13; x+=3) { R(x, 8, 2, 2, blue); R(x, 11, 2, 2, x==7?coral:blue); }
                break;
            case Icon.Map:
                R(2, 4, 12, 9, leaf); R(6, 3, 4, 9, paper);
                for (int i=0; i<7; i++) R(2+i, 5+i, 2, 2, blue);
                R(9, 3, 4, 4, coral); R(10, 6, 2, 2, coral); R(10, 4, 2, 1, paper);
                break;
            case Icon.Home:
                R(3, 7, 10, 7, paper); R(7, 9, 3, 5, blue);
                for (int i = 0; i < 6; i++) R(7-i, 2+i, 2+i*2, 1, coral);
                break;
            case Icon.Star:
                R(7, 1, 2, 8, gold); R(6, 4, 4, 7, gold); R(1, 6, 14, 1, gold); R(3, 7, 10, 1, gold);
                R(4, 8, 8, 4, gold); R(3, 11, 3, 2, gold); R(10, 11, 3, 2, gold);
                R(6, 6, 2, 2, paper); break;
            case Icon.Drop:
                for (int i=0; i<5; i++) R(7-i, 1+i*2, 2+i*2, 2, blue);
                R(4, 10, 8, 3, blue); R(6, 13, 4, 1, blue); R(5, 7, 2, 4, mist); break;
            case Icon.Bolt:
                for (int i=0; i<7; i++) { R(7-i/2, 1+i, 5, 1, gold); R(7-i/2, 7+i, 5, 1, coral); }
                R(4, 6, 8, 2, gold); break;
            case Icon.Check:
                for (int i = 0; i<4; i++) R(2+i,7+i,3,3,leaf);
                for (int i = 0; i<8; i++) R(5+i,10-i,3,3,leaf);
                break;
        }
        for (int i = size; i < pixels.Length - size; i++)
        {
            if (pixels[i].a == 0 || pixels[i].Equals(ink)) continue;
            void Border(int j) { if (pixels[j].a == 0) pixels[j] = ink; }
            Border(i-1); Border(i+1); Border(i-size); Border(i+size);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Nami " + icon, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return cache[(int)icon] = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
    }
}
