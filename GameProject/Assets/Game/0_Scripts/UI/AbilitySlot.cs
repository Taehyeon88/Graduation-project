using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class AbilitySlot   //정보 패널의 특성·소문 공용 슬롯 (비면 root를 통째로 숨기고, root가 없으면 Null_Text만 켠다)
{
    [SerializeField] private GameObject root;   //슬롯 전체 묶음. 지정하면 빈 슬롯을 통째로 숨김
    [SerializeField] private Image icon;   //소문 슬롯은 비워 둔다
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text nullText;

    public void SetUp(string name, string desc, Sprite sprite)
    {
        if (root != null) root.SetActive(true);
        if (icon != null)
        {
            icon.gameObject.SetActive(true);
            icon.sprite = sprite;
            icon.enabled = sprite != null;   //이미지가 없는 항목은 흰 사각형을 숨김
        }
        nameText.gameObject.SetActive(true);
        description.gameObject.SetActive(true);
        if (nullText != null) nullText.gameObject.SetActive(false);
        nameText.text = RichTextFormatter.Format(name);
        description.text = RichTextFormatter.Format(desc);
    }

    public void Clear()
    {
        if (root != null)
        {
            root.SetActive(false);
            return;
        }

        if (icon != null) icon.gameObject.SetActive(false);
        nameText.gameObject.SetActive(false);
        description.gameObject.SetActive(false);
        nullText.gameObject.SetActive(true);
    }
}
