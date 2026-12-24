using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;//
using System.IO;

using System;

[Serializable]
public class AudioConfig
{
    // Audioフォルダのルートパス
    public string audioRootPath;
}

//ゲーム中に使う音を管理するクラス（外部参照）
public class SoundManager : MonoBehaviour
{
    //シングルトン　
    public static SoundManager Instance;

    [Header("AudioSource")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource seSource;

    //読み込んだBGM一覧
    private Dictionary<string, AudioClip> bgmList = new Dictionary<string, AudioClip>();

    //読み込んだSE一覧
    private Dictionary<string, AudioClip> seList = new Dictionary<string, AudioClip>();

    //BGMフォルダ
    private string bgmFolder;
    //SEフォルダ
    private string seFolder;

    // AudioConfig.jsonのパス
    private string configPath;

    // 音声の読み込みが完了したか
    private bool isLoaded = false;

    private string reservedBGM;
    private bool reservedLoop;

    // 外部から確認できるようにする
    public bool IsLoaded => isLoaded;

    //シングルトンの初期化
    private void Awake()
    {
        //シングルトン化
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 設定ファイルを読み込む
        AudioConfig config = LoadConfig();

#if UNITY_EDITOR

        // エディタではプロジェクト直下
        string basePath = Directory.GetParent(Application.dataPath).FullName;

#else

    // ビルド後は実行ファイルのあるフォルダ
    string basePath = Directory.GetParent(Application.dataPath).FullName;

#endif

        // Audioフォルダのパス
        string rootPath = Path.Combine(basePath, config.audioRootPath);

        // BGM・SEフォルダ
        bgmFolder = Path.Combine(rootPath, "BGM");
        seFolder = Path.Combine(rootPath, "SE");

        // フォルダが無ければ作成
        Directory.CreateDirectory(bgmFolder);
        Directory.CreateDirectory(seFolder);

        // 確認用ログ
        Debug.Log($"Audio : {rootPath}");
    }

    //ゲーム開始時
    private void Start()
    {
        StartCoroutine(LoadAllAudio());
    }

    //BGM再生
    public void PlayBGM(string name, bool loop = true)
    {
        //名前で探してBGMが存在しない場合は再生しない
        if (!isLoaded)
        {
            // 読み込みが完了していない場合は予約する
            reservedBGM = name;
            reservedLoop = loop;
            return;
        }

        //名前で探してBGMが存在しない場合は再生しない
        if (!bgmList.ContainsKey(name))
            return;

        //BGM再生
        bgmSource.clip = bgmList[name];
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    //BGM停止
    public void StopBGM()
    { 
        bgmSource.Stop();//BGM停止
    }

    //SE再生
    public void PlaySE(string name)
    {
        //名前で探してSEが存在しない場合は再生しない
        if (!seList.ContainsKey(name))
            return;

        seSource.PlayOneShot(seList[name]);//名前で指定されたSEを再生
    }

    //BGM変更（フェードアウト→変更→フェードイン）
    public void ChangeBGM(string name)
    {
        StartCoroutine(ChangeBGMCoroutine(name));
    }

    //BGM変更コルーチン
    private IEnumerator ChangeBGMCoroutine(string name)
    {
        while (bgmSource.volume > 0)
        {
            bgmSource.volume -= Time.deltaTime;
            yield return null;
        }

        PlayBGM(name);

        while (bgmSource.volume < 1)
        {
            bgmSource.volume += Time.deltaTime;
            yield return null;
        }

        bgmSource.volume = 1;
    }

    //AudioClip登録
    //BGM
    public void RegisterBGM(string name, AudioClip clip)
    {
        bgmList[name] = clip;//名前で指定されたBGMを登録
    }

    //SE
    public void RegisterSE(string name, AudioClip clip)
    {
        seList[name] = clip;//名前で指定されたSEを登録
    }

    //ファイルの拡張子からAudioTypeを取得
    private AudioType GetAudioType(string path)
    {
        // 拡張子を小文字で取得
        string ext = Path.GetExtension(path).ToLower();

        // 拡張子に応じてAudioTypeを返す
        switch (ext)
        {
            case ".mp3":
                return AudioType.MPEG;

            case ".wav":
                return AudioType.WAV;

            case ".ogg":
                return AudioType.OGGVORBIS;

            case ".aiff":
                return AudioType.AIFF;

            default:
                return AudioType.UNKNOWN;
        }
    }

    //AudioClip読み込み
    private IEnumerator LoadAudio(string path, bool isBGM)
    {
        // ファイルの拡張子からAudioTypeを取得
        AudioType type = GetAudioType(path);

        // 未対応形式の場合は警告を出して終了
        if (type == AudioType.UNKNOWN)
        {
            Debug.LogWarning($"未対応形式 : {path}");
            yield break;
        }

        // UnityWebRequestを使用してAudioClipを読み込む
        using UnityWebRequest request =
            UnityWebRequestMultimedia.GetAudioClip("file://" + path, type);

        // リクエストを送信して完了まで待機
        yield return request.SendWebRequest();

        // エラーが発生した場合はログを出力して終了
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(request.error);
            yield break;
        }

        // AudioClipを取得
        AudioClip clip = DownloadHandlerAudioClip.GetContent(request);

        // ファイル名から拡張子を除いた名前を取得
        string name = Path.GetFileNameWithoutExtension(path);

        // AudioClipを登録
        if (isBGM)
            RegisterBGM(name, clip);
        else
            RegisterSE(name, clip);

        // 読み込み完了ログを出力
        Debug.Log($"{name} を読み込みました");
    }

    //AudioClip読み込み（BGM/SE共通）
    private IEnumerator LoadAllAudio()
    {
        // BGM
        foreach (string file in Directory.GetFiles(bgmFolder))
        {
            yield return StartCoroutine(LoadAudio(file, true));
        }

        // SE
        foreach (string file in Directory.GetFiles(seFolder))
        {
            yield return StartCoroutine(LoadAudio(file, false));
        }

        // 読み込み完了
        isLoaded = true;

        Debug.Log("音声読み込み完了");


        if (!string.IsNullOrEmpty(reservedBGM))
        {
            PlayBGM(reservedBGM, reservedLoop);

            reservedBGM = null;
        }
    }

    // AudioConfig.jsonを読み込む
    private AudioConfig LoadConfig()
    {
        // JSONファイルのパス
        configPath = Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            "AudioConfig.json");

        // 無ければ作成
        if (!File.Exists(configPath))
        {
            AudioConfig config = new AudioConfig();

            // デフォルトはAudioフォルダ
            config.audioRootPath = "Audio";

            string json = JsonUtility.ToJson(config, true);

            File.WriteAllText(configPath, json);

            return config;
        }

        string text = File.ReadAllText(configPath);

        return JsonUtility.FromJson<AudioConfig>(text);
    }

    //BGMが再生中かどうか
    public bool IsBGMPlaying()
    {
        return bgmSource.isPlaying;
    }

}
