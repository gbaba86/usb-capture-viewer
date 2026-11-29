using LibVLCSharp.Shared;
using System.Diagnostics;
using System.Text.Json;

namespace SwitchCaptureViewer;

internal static class LanguagePlaybackChecks
{
    public static void Run(SettingsStore store,string? clip)
    {
        if(clip is null||!File.Exists(clip))throw new ArgumentException("Supply --test-clip with a synthetic local file");
        using var form=new MainForm(store,clip,true);_=form.Handle;
        form.BeginInvoke(async()=>{try{await form.VerifyLanguagePlayback();}finally{form.Dispose();Application.ExitThread();}});
        Application.Run(new ApplicationContext());
    }
}
internal sealed partial class MainForm
{
    internal async Task VerifyLanguagePlayback()
    {
        Directory.CreateDirectory(store.Root);var checks=new List<string>();
        void Check(bool pass,string text){if(!pass)throw new InvalidOperationException(text);checks.Add(text);}
        try
        {
            Check(!Visible&&testClip is not null,"Hidden synthetic playback test; no physical video/audio inputs");
            await Task.Run(()=>Core.Initialize(Path.Combine(AppContext.BaseDirectory,"libvlc","win-x64")));
            vlc=await Task.Run(()=>new LibVLC("--quiet","--no-video-title-show","--no-snapshot-preview","--drop-late-frames"));
            mute.Checked=true;await StartAsync();var watch=Stopwatch.StartNew();
            while(watch.Elapsed.TotalSeconds<15&&(media?.Statistics.DecodedVideo<5||media?.Statistics.DecodedAudio<5))await Task.Delay(100);
            Check(active&&player is not null&&player.IsPlaying&&media?.Statistics.DecodedAudio>0,"Portable runtime decodes synthetic video and muted audio");
            var originalPlayer=player;var originalMedia=media;int videoBefore=media!.Statistics.DisplayedPictures,audioBefore=media.Statistics.DecodedAudio;
            uiLanguage.SelectedIndex=1;await Task.Delay(700);
            Check(full.Text=="เต็มจอ  F11"&&ReferenceEquals(player,originalPlayer)&&ReferenceEquals(media,originalMedia)&&active,"Switching to Thai keeps the existing active player and media");
            ToggleFullscreen();uiLanguage.SelectedIndex=0;await Task.Delay(700);ToggleFullscreen();
            Check(full.Text=="Fullscreen  F11"&&ReferenceEquals(player,originalPlayer)&&player!.IsPlaying,"English switch across fullscreen preserves playback");
            Check(media!.Statistics.DisplayedPictures>videoBefore&&media.Statistics.DecodedAudio>audioBefore,"Video and audio decoding continue while switching UI language");
            Check(store.Load().UiLanguage=="en"&&mute.Checked,"Language persists without changing mute state");
            await StopAsync(UiText.Text("ทดสอบหยุดแล้ว"));
            Check(!active&&player is null&&media is null,"Synthetic player releases cleanly after test");
            File.WriteAllText(Path.Combine(store.Root,"language-playback-test.json"),JsonSerializer.Serialize(new{Passed=true,Checks=checks,PhysicalCaptureOpened=false,UserWindowShown=Visible},new JsonSerializerOptions{WriteIndented=true}));
        }
        catch(Exception e){Environment.ExitCode=2;File.WriteAllText(Path.Combine(store.Root,"language-playback-test.json"),JsonSerializer.Serialize(new{Passed=false,Checks=checks,Failure=e.ToString()},new JsonSerializerOptions{WriteIndented=true}));await ReleasePlayerAsync();}
    }
}
