using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatusEffectsUI : MonoBehaviour
{
    [SerializeField] private StatusEffectUI statusEffectPrefab;

    private Dictionary<StatusEffectType, StatusEffectUI> statusEffectUIs = new();

    //마우스가 올라간 아이콘의 효과 종류
    public bool TryGetIconAt(Vector2 screenPoint, Camera camera, out StatusEffectType type)
    {
        foreach (var pair in statusEffectUIs)
        {
            if (!pair.Value.GetScreenRect(camera).Contains(screenPoint)) continue;

            type = pair.Key;
            return true;
        }

        type = default;
        return false;
    }

    public bool TryGetIconRect(StatusEffectType type, Camera camera, out Rect rect)
    {
        if (statusEffectUIs.TryGetValue(type, out StatusEffectUI icon))
        {
            rect = icon.GetScreenRect(camera);
            return true;
        }

        rect = default;
        return false;
    }

    //모든 아이콘을 감싸는 화면 영역 (아이콘이 없으면 false)
    public bool TryGetAllIconsRect(Camera camera, out Rect rect)
    {
        bool found = false;
        rect = default;
        foreach (StatusEffectUI icon in statusEffectUIs.Values)
        {
            Rect iconRect = icon.GetScreenRect(camera);
            rect = found ? Rect.MinMaxRect(Mathf.Min(rect.xMin, iconRect.xMin), Mathf.Min(rect.yMin, iconRect.yMin), Mathf.Max(rect.xMax, iconRect.xMax), Mathf.Max(rect.yMax, iconRect.yMax)) : iconRect;
            found = true;
        }
        return found;
    }

    public void UpdateStatusEffect(StatusEffectType statusEffectType, int stackCount, Sprite sprite = null)
    {
        if (stackCount == 0)
        {
            if (statusEffectUIs.ContainsKey(statusEffectType))
            {
                StatusEffectUI statusEffectUI = statusEffectUIs[statusEffectType];
                statusEffectUIs.Remove(statusEffectType);
                Destroy(statusEffectUI.gameObject);
            }
        }
        else
        {
            SoundSystem.Instance.PlaySound(2002);   //상태효과 획득 사운드

            if (!statusEffectUIs.ContainsKey(statusEffectType))
            {
                StatusEffectUI statusEffectUI = Instantiate(statusEffectPrefab, transform);
                statusEffectUIs.Add(statusEffectType, statusEffectUI);
            }
            statusEffectUIs[statusEffectType].Set(sprite, stackCount);
        }
    }
}
