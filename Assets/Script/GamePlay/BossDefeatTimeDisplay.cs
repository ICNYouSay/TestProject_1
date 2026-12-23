
using UnityEngine;
using TMPro;
using System;

public class BossDefeatTimeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timeText;

    private void Start()
    {
        // ƒ{ƒX‚ğ“|‚µ‚Ä‚¢‚È‚¢ê‡
        if (!GameData.IsBossDefeated)
        {
            timeText.text = "“¢”°ŠÔ\n--:--";
            return;
        }

        // “¢”°ŠÔ‚ğ•ªE•b‚É•ÏŠ·
        TimeSpan time = TimeSpan.FromSeconds(GameData.BossDefeatTime);

        timeText.text = $"“¢”°ŠÔ\n{(int)time.TotalMinutes:00}:{time.Seconds:00}";
    }
}
