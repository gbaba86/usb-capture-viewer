using System.Text.Json;

namespace SwitchCaptureViewer;

internal static class LanguageChecks
{
    public static void Run(SettingsStore store)
    {
        Directory.CreateDirectory(store.Root);var checks=new List<string>();
        void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);checks.Add(message);}
        try
        {
            var fresh=new SettingsStore(Path.Combine(store.Root,"fresh"));
            Check(fresh.Load().UiLanguage=="en","First launch defaults to English independent of Windows language");
            var legacy=new SettingsStore(Path.Combine(store.Root,"legacy"));Directory.CreateDirectory(legacy.Root);
            File.WriteAllText(legacy.SettingsPath,"{\"VideoId\":\"fixture-video\",\"AudioId\":\"fixture-audio\",\"Volume\":41,\"AudioConfigured\":true}");
            Check(legacy.Load().UiLanguage=="en"&&legacy.Load().Volume==41&&legacy.Load().VideoId=="fixture-video","Old settings gain English while preserving device and volume values");
            legacy.Save(new(){UiLanguage="invalid"});Check(legacy.Load().UiLanguage=="en","Unknown language falls back to English");
            UiText.SetLanguage("en");using var form=new MainForm(store,null,true,true);form.VerifyLanguageChecks(Check);
            SavePreview(form,Path.Combine(store.Root,"UI-English.png"));
            UiText.SetLanguage("th");using(var dialog=new CaptureSettingsForm(null,new()))
            {Check(Flatten(dialog).Any(c=>c.Text=="บันทึก"),"Thai settings dialog includes translated actions");}
            UiText.SetLanguage("en");using(var dialog=new CaptureSettingsForm(null,new()))
            {
                Check(!Flatten(dialog).Any(c=>c.Text.Any(ch=>ch>='ก'&&ch<='๙')),"English settings dialog has no untranslated Thai copy");
                dialog.PreviewOnly=true;SavePreview(dialog,Path.Combine(store.Root,"Settings-English.png"));
                var save=Flatten(dialog).OfType<Button>().Single(b=>b.Text=="Save");
                var point=dialog.PointToClient(save.PointToScreen(Point.Empty));
                Check(point.Y>=0&&point.Y+save.Height<=dialog.ClientSize.Height,"Settings save action fits inside the dialog footer");
            }
            File.WriteAllText(Path.Combine(store.Root,"language-test.json"),JsonSerializer.Serialize(new{Passed=true,Checks=checks,PhysicalCaptureOpened=false,UserWindowsControlled=false},new JsonSerializerOptions{WriteIndented=true}));
        }
        catch(Exception e){Environment.ExitCode=2;File.WriteAllText(Path.Combine(store.Root,"language-test.json"),JsonSerializer.Serialize(new{Passed=false,Checks=checks,Failure=e.ToString()},new JsonSerializerOptions{WriteIndented=true}));}
        finally{UiText.SetLanguage("en");}
    }
    internal static IEnumerable<Control> Flatten(Control control)
    {yield return control;foreach(Control child in control.Controls)foreach(var nested in Flatten(child))yield return nested;}
    internal static void SavePreview(Form form,string path)
    {
        // Render only this fixture's controls off-screen without activation, taskbar entry or capture.
        form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new(-30000,-30000);
        form.Show();form.PerformLayout();form.Refresh();
        using var image=new Bitmap(form.Width,form.Height);form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(path);form.Hide();
    }
}

internal sealed partial class MainForm
{
    internal void VerifyLanguageChecks(Action<bool,string> check)
    {
        check(!Visible&&!active&&player is null,"Hidden language test does not open physical capture or user windows");
        // Fixture choices have no physical device; language changes must never enumerate or reconnect.
        populating=true;
        video.Items.Add(UiText.Text("— เลือกอุปกรณ์วิดีโอ —"));audio.Items.Add(UiText.Text("ไม่รับเสียง"));
        CaptureDevice v=new("fixture-video","Fixture video"),a=new("fixture-audio","Fixture audio");
        video.Items.Add(v);audio.Items.Add(a);video.SelectedIndex=1;audio.SelectedIndex=1;
        settings.VideoId=v.Id;settings.AudioId=a.Id;settings.AudioConfigured=true;
        settings.Mode=new(1920,1080,60,"MJPG");settings.CacheMs=50;volume.Value=41;mute.Checked=true;populating=false;
        UpdateVolumeText();UpdateModeText();
        UiText.Bind(status,()=>UiText.Format("กำลังรับภาพ {0} × {1}",1920,1080));
        uiLanguage.SelectedIndex=1;
        check(full.Text=="เต็มจอ  F11"&&configure.Text=="ตั้งค่าภาพ / เสียง"&&volumeLabel.Text=="ระดับเสียง  41%","Changing selector applies Thai to controls and formatted labels immediately");
        check(status.Text=="กำลังรับภาพ 1920 × 1080"&&video.AccessibleName=="อุปกรณ์วิดีโอ","Language switch updates status and accessible names");
        check(store.Load().UiLanguage=="th","Selected Thai language persists for next launch");
        uiLanguage.SelectedIndex=0;
        check(full.Text=="Fullscreen  F11"&&configure.Text=="Video / audio settings"&&volumeLabel.Text=="Volume  41%","Switching back updates English labels without restart");
        check(status.Text=="Live video 1920 × 1080"&&video.AccessibleName=="Video device","Formatted status and accessibility round-trip to English");
        check(ReferenceEquals(video.SelectedItem,v)&&ReferenceEquals(audio.SelectedItem,a)&&!active&&player is null,"Language switch retains selections and never starts a capture session");
        var saved=store.Load();check(saved.VideoId==v.Id&&saved.AudioId==a.Id&&saved.Mode==settings.Mode&&saved.CacheMs==50&&saved.Volume==41&&saved.Muted&&saved.UiLanguage=="en","Language save preserves device IDs, mode, cache, volume and mute");
        check(video.Items[0]?.ToString()=="— Select a video device —"&&audio.Items[0]?.ToString()=="No audio","Choice placeholders translate without replacing device names");
        check(!LanguageChecks.Flatten(this).Where(c=>c!=uiLanguage).Any(c=>c.Text.Any(ch=>ch>='ก'&&ch<='๙')),"English main window has no untranslated Thai copy");
        ToggleMenu();uiLanguage.SelectedIndex=1;check(menu.Text=="แสดงเมนู  Tab"&&!sidebar.Visible,"Collapsed menu state and caption survive language changes");
        ToggleMenu();ToggleFullscreen();uiLanguage.SelectedIndex=0;check(fullscreen&&!header.Visible&&!sidebar.Visible&&!footer.Visible,"Changing language retains fullscreen and hidden controls");ToggleFullscreen();
        check(!fullscreen&&!settings.MenuCollapsed&&store.Load().UiLanguage=="en","Windowed menu preference and English language are restored");
        UiText.Bind(status,"Synthetic UI preview — no physical capture running");
        uiLanguage.SelectedIndex=1;LanguageChecks.SavePreview(this,Path.Combine(store.Root,"UI-Thai.png"));uiLanguage.SelectedIndex=0;
    }
}
