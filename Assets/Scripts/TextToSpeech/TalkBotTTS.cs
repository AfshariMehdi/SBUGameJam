using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Text;
using System.Diagnostics;
using Debug = UnityEngine.Debug;


public class TalkBotTTS : MonoBehaviour
{
    [Header("UI")]
    public TMP_InputField input;
    public TMP_Text output;
    public Button submit;

    [Header("Auth")]
    [SerializeField] private string apiKey = "YOUR_API_KEY"; // Bearer token

    [Header("TTS Settings")]
    public string server = "farsi";     // "farsi" یا "azure"
    public string sound = "3";          // فقط برای server=farsi
    public string voice = "fa-IR-FaridNeural"; // فقط برای server=azure (یا نام کامل صدا)

    private const string Url = "https://api.talkbot.ir/v1/media/text-to-speech/REQ";

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        submit.onClick.AddListener(OnClick);
    }

    void OnClick()
    {
        var text = (input != null) ? input.text : "";
        if (string.IsNullOrWhiteSpace(text))
        {
            SetOutput("متن خالیه 🙂");
            return;
        }

        StartCoroutine(RequestTTS(text));
    }

   IEnumerator RequestTTS(string text)
{
    SetOutput("در حال ارسال درخواست...");

    // Form-data طبق مستندات
    WWWForm form = new WWWForm();
    form.AddField("text", text);
    form.AddField("server", server);

    if (server == "farsi")
        form.AddField("sound", sound);
    else if (server == "azure")
        form.AddField("voice", voice);

    var sw = new Stopwatch();
    sw.Start();

    using (UnityWebRequest req = UnityWebRequest.Post(Url, form))
    {
        req.timeout = 30; // برای گیم جم خوبه، گیر نکنه
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);

        // لاگ: چی داری می‌فرستی (بدون لو دادن کامل کلید)
        Debug.Log(
            "[TalkBotTTS] Sending Request\n" +
            CurlLike(req, Url, MaskKey(apiKey), server, sound, voice, text)
        );

        yield return req.SendWebRequest();

        sw.Stop();

        // اطلاعات پایه
        long status = req.responseCode;
        string result = req.result.ToString();
        string err = req.error;
        string body = req.downloadHandler != null ? req.downloadHandler.text : "";
        string headers = DumpHeaders(req);

        // اگر فایل باینری برگشته باشه، downloadHandler.text ممکنه خالی/خراب باشه
        // برای دیباگ، طول داده‌ی خام رو هم نشون می‌دیم
        int bytesLen = req.downloadHandler != null && req.downloadHandler.data != null
            ? req.downloadHandler.data.Length
            : 0;

        // لاگ کامل برای دیباگ
        Debug.Log(
            "[TalkBotTTS] Response\n" +
            $"Time: {sw.ElapsedMilliseconds}ms\n" +
            $"HTTP: {status}\n" +
            $"Result: {result}\n" +
            $"Error: {err}\n" +
            $"Bytes: {bytesLen}\n" +
            $"Headers:\n{headers}\n" +
            $"Body(trunc): {Trunc(body, 1200)}\n"
        );

        // خطاهای شبکه/پروتکل
        if (req.result == UnityWebRequest.Result.ConnectionError ||
            req.result == UnityWebRequest.Result.ProtocolError)
        {
            SetOutput(
                "خطا در درخواست ❌\n" +
                $"HTTP: {status}\n" +
                $"Result: {result}\n" +
                $"Error: {err}\n\n" +
                $"Body:\n{Trunc(body, 1200)}"
            );
            yield break;
        }

        // موفق: اول body خام رو نشون بده
        SetOutput(Trunc(body, 1200));

        // 1) اگر body خودش لینک خالص بود
        if (!string.IsNullOrEmpty(body) && LooksLikeUrl(body))
        {
            yield return DownloadAndPlay(body.Trim());
            yield break;
        }

        // 2) اگر JSON بود و توش URL داشت
        string extractedUrl = TryExtractUrlFromJson(body);
        if (!string.IsNullOrEmpty(extractedUrl))
        {
            SetOutput("Audio URL:\n" + extractedUrl);
            yield return DownloadAndPlay(extractedUrl);
            yield break;
        }

        // 3) بعضی سرویس‌ها لینک رو توی header می‌دن (مثلا Location)
        string location = req.GetResponseHeader("Location");
        if (!string.IsNullOrEmpty(location) && LooksLikeUrl(location))
        {
            SetOutput("Audio URL (Location header):\n" + location);
            yield return DownloadAndPlay(location);
            yield break;
        }

        // اگر هیچکدوم نبود:
        SetOutput("پاسخ دریافت شد ولی لینک/فرمت قابل تشخیص نبود. لاگ کنسول رو ببین.");
    }
}

    IEnumerator DownloadAndPlay(string audioUrl)
    {
        SetOutput("در حال دانلود صدا...");

        AudioType type = GuessAudioType(audioUrl);

        using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(audioUrl, type))
        {
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.ConnectionError ||
                req.result == UnityWebRequest.Result.ProtocolError)
            {
                SetOutput("خطا در دانلود صوت: " + req.error);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
            audioSource.clip = clip;
            audioSource.Play();

            SetOutput("پخش شد ✅");
        }
    }

    void SetOutput(string msg)
    {
        if (output != null) output.text = msg;
    }

    static bool LooksLikeUrl(string s)
    {
        s = s.Trim();
        return s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    static AudioType GuessAudioType(string url)
    {
        url = url.ToLowerInvariant();
        if (url.Contains(".wav")) return AudioType.WAV;
        if (url.Contains(".mp3")) return AudioType.MPEG;
        if (url.Contains(".ogg")) return AudioType.OGGVORBIS;
        return AudioType.UNKNOWN;
    }

    // چون فرمت پاسخ دقیق تو مستندات این صفحه مشخص نشده،
    // چند کلید رایج رو حدسی چک می‌کنیم.
    static string TryExtractUrlFromJson(string json)
    {
        // راه ساده و مقاوم برای گیم‌جم: regex سبک برای url
        // (بدون اضافه کردن JSON parser خارجی)
        // اگر خواستی حرفه‌ای‌ترش کنیم، می‌تونیم Newtonsoft JSON اضافه کنیم.
        var patterns = new[]
        {
            "\"url\"\\s*:\\s*\"(.*?)\"",
            "\"link\"\\s*:\\s*\"(.*?)\"",
            "\"file\"\\s*:\\s*\"(.*?)\"",
            "\"audio\"\\s*:\\s*\"(.*?)\""
        };

        foreach (var p in patterns)
        {
            var m = System.Text.RegularExpressions.Regex.Match(json, p);
            if (m.Success && m.Groups.Count > 1)
            {
                var candidate = m.Groups[1].Value.Replace("\\/", "/");
                if (LooksLikeUrl(candidate)) return candidate;
            }
        }
        return null;
    }
    static string Trunc(string s, int max = 600)
{
    if (string.IsNullOrEmpty(s)) return s;
    s = s.Replace("\r", "\\r").Replace("\n", "\\n");
    return s.Length <= max ? s : s.Substring(0, max) + $" ... (len={s.Length})";
}

static string DumpHeaders(UnityWebRequest req)
{
    var dict = req.GetResponseHeaders();
    if (dict == null) return "(no headers)";
    var sb = new StringBuilder();
    foreach (var kv in dict)
        sb.AppendLine($"{kv.Key}: {kv.Value}");
    return sb.ToString();
}

static string CurlLike(UnityWebRequest req, string url, string apiKeyMasked, string server, string sound, string voice, string text)
{
    // فرم/بدنه دقیق curl رو نمی‌سازیم چون UnityWebRequest.Post خودش multipart/form-data می‌سازه
    // ولی برای دیباگ “چی فرستادی” این خیلی کمک می‌کنه:
    return
        $"POST {url}\n" +
        $"Authorization: Bearer {apiKeyMasked}\n" +
        $"Fields: server={server}, sound={sound}, voice={voice}, text={Trunc(text, 120)}";
}

string MaskKey(string key)
{
    if (string.IsNullOrEmpty(key)) return "(empty)";
    if (key.Length <= 6) return "***";
    return key.Substring(0, 3) + "..." + key.Substring(key.Length - 3);
}
    
}


