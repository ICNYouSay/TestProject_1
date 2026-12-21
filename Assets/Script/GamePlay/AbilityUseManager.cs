using UnityEngine;

public class AbilityUseManager : MonoBehaviour
{
	[Header("アビ枠")]
	public GameObject[] AbilityButton;


	// Start is called once before the first execution of Update after the MonoBehaviour is created
	void Start()
	{
		CloseAbilityUseMenu();
    }

	// Update is called once per frame
	void Update()
	{
		
	}

	public void OpenAbilityUseMenu()
	{
		for (int i = 0; i < AbilityButton.Length; i++)
		{
			AbilityButton[i].SetActive(true);
		}
	}

	public void CloseAbilityUseMenu()
	{
		for (int i = 0; i < AbilityButton.Length; i++)
		{
			AbilityButton[i].SetActive(false);
		}
	}

	public void UpdateCursor(Vector2 input)
	{
		// 入力に応じてカーソルを移動させる処理をここに追加
		if (input.magnitude > 0.1f) // 入力がある場合のみ処理
		{ 
			
		}
    }
}
