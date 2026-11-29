using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace SwitchCaptureViewer;

// Source strings are Thai for the original UI; the embedded English catalogue is complete.
// No UI text, device name or preference is sent to a translation service.
internal static class UiText
{
    static readonly Dictionary<string,string> english = LoadEnglish();
    static readonly Dictionary<string,string> source = english.ToDictionary(p=>p.Value,p=>p.Key,StringComparer.Ordinal);
    static readonly ConditionalWeakTable<Control,Binding> bindings = new();
    sealed class Binding { public Func<string>? Text; public string? Accessible; }
    public static string Language {get;private set;}="en";
    public static string Normalize(string? language)=>language=="th"?"th":"en";
    public static void SetLanguage(string? language)=>Language=Normalize(language);
    static Dictionary<string,string> LoadEnglish()
    {
        using var stream=typeof(UiText).Assembly.GetManifestResourceStream("SwitchCaptureViewer.Localization.en.json")!;
        return JsonSerializer.Deserialize<Dictionary<string,string>>(stream)!;
    }
    public static string Text(string text)
    {
        if(source.TryGetValue(text,out var original))text=original;
        if(english.TryGetValue(text,out var translation))return Language=="th"?text:translation;
        foreach(var pair in english.Where(p=>p.Key.EndsWith(": ",StringComparison.Ordinal)))
        {
            if(text.StartsWith(pair.Key,StringComparison.Ordinal))return (Language=="th"?pair.Key:pair.Value)+Text(text[pair.Key.Length..]);
            if(text.StartsWith(pair.Value,StringComparison.Ordinal))return (Language=="th"?pair.Key:pair.Value)+Text(text[pair.Value.Length..]);
        }
        return text;
    }
    public static string Format(string template,params object?[] args)=>string.Format(CultureInfo.InvariantCulture,Text(template),args);
    public static void Bind(Control control,string text)=>Bind(control,()=>Text(text));
    public static void Bind(Control control,Func<string> text)
    {
        bindings.GetValue(control,_=>new Binding()).Text=text;control.Text=text();
    }
    public static void Accessible(Control control,string text)
    {
        bindings.GetValue(control,_=>new Binding()).Accessible=text;control.AccessibleName=Text(text);
    }
    public static void Apply(Control root)
    {
        if(bindings.TryGetValue(root,out var binding))
        {
            if(binding.Text is not null)root.Text=binding.Text();
            if(binding.Accessible is not null)root.AccessibleName=Text(binding.Accessible);
        }
        foreach(Control child in root.Controls)Apply(child);
    }
}
