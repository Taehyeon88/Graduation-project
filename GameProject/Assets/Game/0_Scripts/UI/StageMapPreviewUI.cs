using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//스테이지 준비 창의 맵 미리보기: 스테이지 데이터(배치 구역·중립지대·장애물·발판)로 아이소 판을 그리고, 칸·소품·깃발에 호버 툴팁을 단다
//이 오브젝트(361×221, 좌상단 피벗) 안에 판 두께·화살표 같은 고정 그림이 있고, 타일과 소품은 그 위에 만든다
public class StageMapPreviewUI : MonoBehaviour
{
    private const float TileWidth = 88f;            //타일 마름모 가로·세로 (판 가로 352 = 4칸)
    private const float TileHeight = 50f;
    private const float BoardCenterX = 179f;        //판 중심 x
    private const float BoardBottomY = 202f;        //판 윗면 아래 꼭짓점 y (위에서 아래로)
    private const float PixelsPerWorldUnit = 22f;   //전투 타일 윗면 가로 4유닛 = 88px
    private const float AlphaHitThreshold = 0.5f;   //마름모 밖은 호버되지 않게

    private static readonly Color AllyColor = new Color32(0x5E, 0x8F, 0xD9, 255);
    private static readonly Color EnemyColor = new Color32(0xD9, 0x64, 0x5E, 255);
    private static readonly Color NormalColor = new Color32(0x76, 0xA0, 0x52, 255);
    private static readonly Color NeutralColor = new Color32(0x5E, 0x66, 0x54, 255);

    [SerializeField] private Sprite tileSprite;
    [SerializeField] private int gridSize = 4;             //전투판 4×4 (combat-rules.md §1)
    [SerializeField] private TooltipHoverUI allyFlagHover;
    [SerializeField] private TooltipHoverUI enemyFlagHover;

    private readonly List<GameObject> spawned = new();
    private Sprite defaultFlagSprite;   //적 깃발 아이콘 원본 (적 대장 스테이지 뒤 복원용)

    //Publics
    public void Build(StageData stage)
    {
        Clear();

        Vector2Int[] neutrals = stage.NeutralPositions ?? Array.Empty<Vector2Int>();
        HashSet<Vector2Int> neutralSet = new(neutrals);
        HashSet<Vector2Int> allyZone = new(CalcSetupPoses(neutrals, 0, 1));
        HashSet<Vector2Int> enemyZone = new(CalcSetupPoses(neutrals, gridSize - 1, -1));

        TooltipContent allyContent = new TooltipContent { Title = "아군 배치 칸", Description = "영웅 카드를 놓는 줄입니다." };   //라벨형은 0.4초 지연이 있어 카드형으로
        TooltipContent enemyContent = new TooltipContent { Title = "적 등장 칸", Description = "적이 나타나는 줄입니다." };
        TooltipContent neutralContent = new TooltipContent { Title = "중립지대", Tag = "지형", Description = "이동·배치할 수 없는 칸입니다.", Status = "지나갈 수 없음", StatusIsGood = false };

        //타일: 먼 칸(x+y 큰 쪽)부터 그려 가까운 칸이 위에 오게
        for (int sum = (gridSize - 1) * 2; sum >= 0; sum--)
        {
            for (int x = 0; x < gridSize; x++)
            {
                int y = sum - x;
                if (y < 0 || y >= gridSize) continue;

                Vector2Int pos = new(x, y);
                Color color = NormalColor;
                TooltipContent content = null;
                if (neutralSet.Contains(pos)) { color = NeutralColor; content = neutralContent; }
                else if (allyZone.Contains(pos)) { color = AllyColor; content = allyContent; }
                else if (enemyZone.Contains(pos)) { color = EnemyColor; content = enemyContent; }

                CreateTile(pos, color, content);
            }
        }

        if (stage.TerrainSpawns != null)
        {
            foreach (TerrainSpawn spawn in SortedFarToNear(stage.TerrainSpawns, s => s.Position))
            {
                if (spawn.Data == null || spawn.Data.Sprite == null) continue;
                TooltipContent content = new TooltipContent { Title = spawn.Data.Name, Tag = "발판", Description = spawn.Data.Description };
                CreateProp(spawn.Data.Name, spawn.Data.Sprite, spawn.Position, content);
            }
        }

        if (stage.ObstacleSpawns != null)
        {
            foreach (ObstacleSpawn spawn in SortedFarToNear(stage.ObstacleSpawns, s => s.Position))
            {
                if (spawn.Data == null || spawn.Data.Sprite == null) continue;
                TooltipContent content = new TooltipContent { Title = spawn.Data.Name, Tag = "장애물", Description = spawn.Data.Description, Status = "지나갈 수 없음", StatusIsGood = false };
                CreateProp(spawn.Data.Name, spawn.Data.Sprite, spawn.Position, content);
            }
        }

        allyFlagHover.SetUp(new TooltipContent { Title = "아군 깃발", Description = "아군 코어입니다. 체력이 0이 되면 패배합니다." });
        enemyFlagHover.SetUp(stage.TotemBoss != null ? BuildBossContent(stage) : new TooltipContent { Title = "적 깃발", Description = "적 코어입니다. 체력이 0이 되면 승리합니다." });
        if (enemyFlagHover.TryGetComponent(out Image flagImage))
        {
            defaultFlagSprite ??= flagImage.sprite;
            Sprite bossSprite = stage.TotemBoss != null ? stage.TotemBoss.Sprite : null;
            flagImage.sprite = bossSprite != null ? bossSprite : defaultFlagSprite;   //적 대장 스테이지는 깃발 아이콘도 대장 이미지로
        }
    }

    private static TooltipContent BuildBossContent(StageData stage)
    {
        TotemBossData boss = stage.TotemBoss;
        string abilities = $"{boss.NutrientName}: {boss.GetNutrientText()}\n{boss.BurstName}: {boss.GetBurstText()}";
        return new TooltipContent
        {
            Title = boss.Name,
            Tag = "적 대장",
            Description = $"{boss.Description}\n{abilities}",
            Status = $"체력 {stage.EnemyCoreHealth}",
            StatusIsGood = false,
        };
    }

    public void Clear()
    {
        foreach (GameObject go in spawned)
            Destroy(go);
        spawned.Clear();
    }

    //Privates
    //칸 중심 (컨테이너 좌상단 기준, y는 아래로 +). +x는 오른쪽 위, +y는 왼쪽 위 (IsoWorld와 같은 방향, (0,0)은 판의 아래 꼭짓점)
    private Vector2 CellCenter(Vector2Int pos)
    {
        float cx = BoardCenterX + (pos.x - pos.y) * TileWidth * 0.5f;
        float cy = BoardBottomY - TileHeight * 0.5f - (pos.x + pos.y) * TileHeight * 0.5f;
        return new Vector2(cx, cy);
    }

    private void CreateTile(Vector2Int pos, Color color, TooltipContent content)
    {
        RectTransform rt = NewRect("Tile_" + pos.x + "_" + pos.y, new Vector2(TileWidth, TileHeight));
        rt.anchoredPosition = ToAnchored(CellCenter(pos));

        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = tileSprite;
        image.color = color;
        image.raycastTarget = content != null;
        if (content == null) return;

        image.alphaHitTestMinimumThreshold = AlphaHitThreshold;
        rt.gameObject.AddComponent<TooltipHoverUI>().SetUp(content);
    }

    //소품(장애물·발판)은 인게임 스프라이트를 그대로 쓰고 피벗을 칸 중심에 둔다. 크기는 전투 타일 가로 4유닛 = 88px 기준
    private void CreateProp(string propName, Sprite sprite, Vector2Int pos, TooltipContent content)
    {
        RectTransform rt = NewRect("Prop_" + propName, sprite.rect.size / sprite.pixelsPerUnit * PixelsPerWorldUnit);
        rt.pivot = sprite.pivot / sprite.rect.size;
        rt.anchoredPosition = ToAnchored(CellCenter(pos));

        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        rt.gameObject.AddComponent<TooltipHoverUI>().SetUp(content);
    }

    private RectTransform NewRect(string objectName, Vector2 size)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        spawned.Add(go);
        return rt;
    }

    private static Vector2 ToAnchored(Vector2 fromTopLeft) => new Vector2(fromTopLeft.x, -fromTopLeft.y);

    //먼 칸(x+y가 큰 쪽)부터 정렬해 가까운 소품이 위에 그려지게
    private static List<T> SortedFarToNear<T>(T[] items, Func<T, Vector2Int> position)
    {
        List<T> list = new(items);
        list.Sort((a, b) => (position(b).x + position(b).y).CompareTo(position(a).x + position(a).y));
        return list;
    }

    //TokenSetup.CalcSetupPoses와 같은 규칙: 라인마다 기본 배치 열(baseX)에서 중립지대가 아닌 첫 칸까지 step 방향으로 이동 (판 밖이면 그 라인 제외)
    private List<Vector2Int> CalcSetupPoses(Vector2Int[] neutrals, int baseX, int step)
    {
        List<Vector2Int> poses = new(gridSize);
        for (int y = 0; y < gridSize; y++)
        {
            Vector2Int pos = new(baseX, y);
            while (Array.IndexOf(neutrals, pos) >= 0)
                pos.x += step;

            if (pos.x < 0 || pos.x >= gridSize) continue;
            poses.Add(pos);
        }
        return poses;
    }
}
