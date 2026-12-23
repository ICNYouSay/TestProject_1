using UnityEngine;

public class GameData
{
	// 選ばれたキャラクターの番号
	public static int SelectedCharacterIndex = 0;

    // 装備しているアビリティ
	public static int[] EquippedAbilities = new int[5] { -1, -1, -1, -1, -1 }; // 初期値は-1（未装備）

    // UIが有効かどうか
	public static bool UIActive = true;

    // ボス討伐時間（秒）
    public static float BossDefeatTime = 0.0f;

    // ボス討伐済みかどうか
    public static bool IsBossDefeated = false;
}
