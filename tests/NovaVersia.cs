// Част от tests\stari.ps1: новата програма чете копие на данните от старата.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

static class Nova
{
    static int fail;
    static void Check(string n, bool ok) { if (!ok) fail++; Console.WriteLine((ok ? "OK    " : "FAIL  ") + n); }
    static string J(object o) { return new JavaScriptSerializer().Serialize(o); }
    static int Main()
    {
        Settings was = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(Path.Combine(App.DataDir, "kontrol.json"), Encoding.UTF8));
        for (int round = 1; round <= 2; round++)   // втория път - вече записани от новата версия
        {
            Settings s = Settings.Load();
            Check("settings, reading " + round, s.Lang == "bg" && !s.TopMost && s.Opacity == 80 && s.QwertyLang == "en" && s.TipShown && s.Layout == "numpad" && s.Predict == was.Predict && s.Learn == was.Learn && s.ShowCustom == was.ShowCustom && s.DefaultsVer == was.DefaultsVer);
            Check("place and size of the keyboards", J(s.Layouts) == J(was.Layouts));
            Check("custom buttons", s.Custom.Count == 8 && J(s.Custom) == J(was.Custom) && s.Custom[0].Active && s.Custom[1].Vk == 0x43);
            Check("keyboard languages " + string.Join(",", s.Langs), s.Langs.Contains("bg") && s.Langs.Contains("en") && s.KeyLayoutFor.Count == 0);
            s.Save();
        }
        Check("learned word, bg", Predictor.Suggest("bg", "максимализъмч", null, 3).Contains("максимализъмче"));
        Check("learned next word, bg", Predictor.Suggest("bg", "", "здравей", 3).Contains("максимализъмче"));
        Check("learned word, en", Predictor.Suggest("en", "numpadtest", null, 3).Contains("numpadtestword"));
        Predictor.Learn("bg", "здравей", "максимализъмче"); Predictor.Save();
        Check("learned words are written again", File.ReadAllText(Path.Combine(App.DataDir, "learned_bg.txt"), Encoding.UTF8).Contains("максимализъмче\t5"));
        return fail;
    }
}
