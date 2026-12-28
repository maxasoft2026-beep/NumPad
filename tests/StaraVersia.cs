// Част от tests\stari.ps1: СТАРАТА програма записва истински настройки и научени думи в своята пробна папка.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

static class Stara
{
    const BindingFlags BF = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static int Main()
    {
        Settings s = Settings.Load();
        s.Lang = "bg"; s.TopMost = false; s.Opacity = 80; s.QwertyLang = "en"; s.TipShown = true; s.Layout = "numpad";
        s.Layouts["numpad"] = new LayoutState { X = 100, Y = 120, W = 300, H = 280, Scale = 120, Dpi = 96, Bar = false };
        s.Custom[0] = new CustomButton { Active = true, Label = "Имейл", Type = "text", Text = "ime@example.com\nред 2" };
        s.Custom[1] = new CustomButton { Active = true, Label = "Копирай", Type = "key", Vk = 0x43, Mods = 2 };
        s.Custom[7] = new CustomButton { Active = false, Label = "Осем", Type = "text", Text = "" };
        s.Save();
        MethodInfo learn = typeof(Predictor).GetMethod("Learn", BF);
        for (int i = 0; i < 4; i++)
        {
            learn.Invoke(null, new object[] { "bg", "здравей", "максимализъмче" });
            learn.Invoke(null, new object[] { "en", "hello", "numpadtestword" });
        }
        Predictor.Save();
        File.WriteAllText(Path.Combine(App.DataDir, "kontrol.json"), new JavaScriptSerializer().Serialize(s), new UTF8Encoding(false));
        Console.WriteLine(App.Version + ": " + string.Join(", ", Array.ConvertAll(Directory.GetFiles(App.DataDir), Path.GetFileName)));
        return 0;
    }
}
