using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class CardSystem : Singleton<CardSystem>
{
    private const int PlaceSoundId = 4002;   //영웅 배치음
    private const int DrawSoundId = 3003;   //카드 드로우 사운드 (장당 1회)
    private static readonly string[] CheatDrawNames = { "견습기사", "기병", "매복자", "축복자" };   //치트 고정 드로우 (에셋명)

    [Header("Card Element")]
    [SerializeField] private HandView handView;
    [SerializeField] private RectTransform handTransform;
    [SerializeField] private RectTransform drawPilePoint;
    [SerializeField] private RectTransform discardPilePoint;

    [Header("Target Element")]
    [SerializeField] private CardArrowView arrowView;   //카드 → 마우스 화살 (비활성 상태로 씬에 배치)

    [Header("Draw (임시 값 - 원작 확인 필요)")]
    [FormerlySerializedAs("drawAmount")]
    [SerializeField] private int startDrawAmount;   //전투 시작 시 드로우 장수

    [Header("Growth Bonus (발동 1회당 수치)")]
    [SerializeField] private int discountAmount = 1;      //공용 트리 절약: 배치 AP 할인량
    [SerializeField] private int minDiscountedCost = 1;   //공용 트리 절약: 할인 후 최소 AP
    [SerializeField] private int placedSpeedBonus = 1;    //공용 트리 속도 훈련: 속도 증가량

    [Header("Card Direct Element")]
    [SerializeField] private float discardDuration = 0.15f;

    private readonly List<Card> drawPile = new();
    private readonly List<Card> discardPile = new();
    private readonly List<Card> hand = new();
    private readonly Queue<PlayCardGA> reservedCards = new();
    private CardView currentSelectedCard;
    private List<Vector2Int> placeablePoses = new();          //선택한 카드의 배치 가능 타일 (카드 변경 시 재계산)
    private HeroPreview heroPreview;                          //배치 미리보기 (TokenGrid 미등록)
    private Vector2Int hoveredPos = Vector2Int.down;          //마지막으로 판정한 마우스 타일
    private bool isDragMode;                                  //드래그로 배치 중 (놓을 때 확정)
    private bool dropRequested;                               //드래그 종료(버튼 놓음) 감지
    private int discountsLeft;                                //공용 트리 절약: 이번 전투에 남은 배치 AP 할인 횟수
    private int speedBoostsLeft;                              //공용 트리 속도 훈련: 이번 전투에 남은 배치 시 속도 증가 횟수

    public static event System.Action PilesReset;     //카드 이동 GA 없이 더미가 바뀔 때 (SetUp 재구성, 희생의 성물 — 더미 UI 갱신용)

    public int DrawPileCount => drawPile.Count;
    public int DiscardPileCount => discardPile.Count;
    public int HandCount => hand.Count;
    public List<Card> DrawPileCards => new(drawPile);
    public List<Card> DiscardPileCards => new(discardPile);

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<DrawCardsGA>(DrawCardsGAPerformer);
        ActionSystem.AttachPerformer<PlayCardGA>(PlayCardGAPerformer);
        ActionSystem.SubscribeReaction<TurnGA>(StartBattlePreReaction, ReactionTiming.PRE);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<DrawCardsGA>();
        ActionSystem.DetachPerformer<PlayCardGA>();
        ActionSystem.UnsubscribeReaction<TurnGA>(StartBattlePreReaction, ReactionTiming.PRE);
    }

    private void Update()
    {
        //예약된 카드 사용이 있고 액션이 종료 되면 다음 예약 실행
        if (reservedCards.Count <= 0 || ActionSystem.Instance.IsPerforming)
            return;

        var playCardGA = reservedCards.Dequeue();
        ActionSystem.Instance.Perform(playCardGA);
    }

    //Publics
    public void SetUp()
    {
        SetUp(GameSystem.Instance.BattleDeck);   //기본 제공 카드 + 선택 카드
    }

    //지정한 영웅들로 드로우 더미 구성 (주점처럼 덱 일부만 쓸 때)
    public void SetUp(IEnumerable<Hero> heroes)
    {
        drawPile.Clear();
        discardPile.Clear();
        hand.Clear();

        List<Hero> pool = heroes != null ? new List<Hero>(heroes) : null;
        if (pool != null && pool.Count > 0)
        {
            TutorialBattleData tutorial = GameSystem.Instance.TutorialBattle;
            if (tutorial != null && !FreePlacement)
            {
                //튜토리얼: 섞지 않고 지정 순서대로 쌓음 (지정에 없는 영웅은 뒤에 그대로)
                foreach (var data in tutorial.DrawOrder)
                {
                    int index = pool.FindIndex(h => h.Data == data);
                    if (index < 0) continue;
                    drawPile.Add(new Card(pool[index]));
                    pool.RemoveAt(index);
                }
                foreach (var hero in pool)
                    drawPile.Add(new Card(hero));
            }
            else
            {
                //Shuffle은 입력 리스트를 비우므로 복사본 사용 (GameSystem.Deck은 보존)
                foreach (var hero in pool.Shuffle())
                    drawPile.Add(new Card(hero));
            }
        }

        PilesReset?.Invoke();
    }

    //AP 없이 카드를 배치하는 씬(주점) 여부
    public bool FreePlacement { get; set; }

    public bool CanPlay(Card card) => TutorialSystem.AllowsCard(card) && (FreePlacement || APSystem.Instance.HasEnoughAP(GetPlayCost(card)));

    //실제 배치 AP — 절약 횟수가 남았으면 할인 (최소 비용까지만, 이미 최소 이하면 할인하지 않음). 카드에 표시하는 비용은 원래 값
    private int GetPlayCost(Card card)
        => discountsLeft > 0 && card.APCost > minDiscountedCost
            ? Mathf.Max(card.APCost - discountAmount, minDiscountedCost)
            : card.APCost;

    //테스트용: 덱과 무관하게 지정한 영웅 카드를 손패에 추가 (에디터 윈도우에서 호출)
    public void AddHeroToHand(HeroData heroData)
    {
        StartCoroutine(AddHeroToHandRoutine(heroData));
    }

    //버린 더미에 있는 해당 영웅의 카드를 뽑을 더미의 임의 위치로 (버린 더미에 없으면 false)
    public bool TryReturnToDrawPile(Hero hero)
    {
        Card card = discardPile.Find(c => c.Unit == hero);
        if (card == null) return false;

        discardPile.Remove(card);
        drawPile.Insert(Random.Range(0, drawPile.Count + 1), card);
        PilesReset?.Invoke();
        return true;
    }

    //배치로 버린 더미에 간 카드를 손패로 되돌림 (주점 취소용)
    public void ReturnCardToHand(Card card)
    {
        StartCoroutine(ReturnCardToHandRoutine(card));
    }

    public void PlayCardTargetMode(CardView cardView)
    {
        if (Interactions.Instance.IsHeroMoveMode)
            return;

        if (!Interactions.Instance.IsCardTargetMode)
        {
            currentSelectedCard = cardView;
            StartCoroutine(CardTargetMode());
        }
        else if (cardView != currentSelectedCard)   //타겟 모드 중, 카드 변경
        {
            ChangeSelectedCard(cardView);
        }
        else                                         //같은 카드 재클릭 = 취소
        {
            ResetSelectMode();
        }
    }

    //카드 드래그 시작: 타겟 모드 진입(이미 진행 중이면 드래그 방식으로 전환), 놓는 위치에 배치
    public void BeginCardDrag(CardView cardView)
    {
        if (Interactions.Instance.IsHeroMoveMode)
            return;

        isDragMode = true;
        dropRequested = false;

        if (!Interactions.Instance.IsCardTargetMode)
        {
            currentSelectedCard = cardView;
            StartCoroutine(CardTargetMode());
        }
        else if (cardView != currentSelectedCard)
        {
            ChangeSelectedCard(cardView);
        }
    }

    //카드 드래그 종료: 타겟 모드가 이미 끝났거나(우클릭 취소 등) 다른 카드면 무시
    public void EndCardDrag(CardView cardView)
    {
        if (!isDragMode || cardView != currentSelectedCard)
            return;

        dropRequested = true;
    }

    //Privates
    private IEnumerator CardTargetMode()
    {
        Interactions.Instance.IsCardTargetMode = true;
        currentSelectedCard.SetSelected(true);

        placeablePoses = GetPlaceablePoses(currentSelectedCard.Card);
        ShowTargetVisuals();

        while (true)
        {
            Vector3 isoPos = TokenSystem.Instance.IsoWorld.MouseIsoTilePosition(1);
            Vector2Int pos = Utility.IsoVectorToVector2Int(isoPos);

            //마우스가 올라간 타일이 배치 가능할 때만 하이라이트 VG·영웅 미리보기 표시
            if (pos != hoveredPos)
            {
                bool placeable = placeablePoses.Contains(pos);
                if (placeable)
                {
                    VisualGridCreator.Instance.ChangeVisualGridPosition(gameObject.GetInstanceID(), pos, "Hero_SetUp_Highlight");
                    heroPreview.TokenTransform.position = new Vector3(pos.x, pos.y, 1);
                }
                else
                {
                    VisualGridCreator.Instance.RemoveVisualGrid(gameObject.GetInstanceID(), "Hero_SetUp_Highlight");
                }
                heroPreview.ChangeState(placeable ? HeroPreview.TokenPreViewState.Positive : HeroPreview.TokenPreViewState.Negative);
                hoveredPos = pos;
            }

            //확정 입력: 클릭 방식은 그리드 클릭, 드래그 방식은 버튼 놓기
            bool confirmed = isDragMode ? dropRequested : Interactions.Instance.GridSelected;
            if (confirmed)
            {
                if (placeablePoses.Contains(pos) && (!isDragMode || Interactions.Instance.IsMouseInGridRange))
                {
                    if (!TutorialSystem.AllowsPlacement(currentSelectedCard.Card, pos))
                    {
                        TutorialSystem.NotifyWrongAction();   //튜토리얼: 지정 칸이 아니면 취소하고 시연을 다시 재생
                        SoundSystem.Instance.PlaySound(22);
                        break;
                    }

                    PlayCardGA playCardGA = new(currentSelectedCard.Card, pos);
                    reservedCards.Enqueue(playCardGA);
                    break;
                }

                SoundSystem.Instance.PlaySound(22);          //잘못된 타일 선택 사운드 재생
                if (isDragMode) break;                       //드래그는 잘못된 위치에 놓으면 취소
            }

            //카드 사용 준비 취소 인터렉션 감지 (카드 뷰가 파괴된 경우 포함)
            if (Interactions.Instance.CancelUse || currentSelectedCard == null)
                break;

            yield return null;
        }

        ResetSelectMode();
    }

    //배치 가능 타일 = 영웅 배치 구역 중 비어있는 타일 (중립 배치 소문이 있는 카드는 기본 배치 열의 비어있는 중립지대 포함)
    private List<Vector2Int> GetPlaceablePoses(Card card)
    {
        List<Vector2Int> result = new(10);
        foreach (var pos in HeroSystem.Instance.SetupPoses)
        {
            if (TokenSystem.Instance.API.IsGridEmpty(pos))
                result.Add(pos);
        }

        if (card.CanPlaceOnNeutral)
        {
            foreach (var pos in HeroSystem.Instance.NeutralSetupPoses)
            {
                if (TokenSystem.Instance.API.GetTokenByPosition(pos) == null)   //중립지대는 토큰이 없어도 막혀 있어 IsGridEmpty를 쓸 수 없음
                    result.Add(pos);
            }
        }
        return result;
    }

    //선택한 카드 기준으로 화살과 영웅 미리보기를 (재)생성 (카드 변경 시에도 호출)
    private void ShowTargetVisuals()
    {
        if (heroPreview != null)
            Destroy(heroPreview.gameObject);
        heroPreview = TokenCreator.Instance.CreateTokenPreview(currentSelectedCard.Card.Unit.Data);

        arrowView.gameObject.SetActive(true);
        arrowView.SetUp(GetCardWorldPosition(currentSelectedCard));

        hoveredPos = Vector2Int.down;               //다음 프레임에 마우스 타일을 다시 판정
    }

    private void ChangeSelectedCard(CardView cardView)
    {
        currentSelectedCard.SetSelected(false);
        currentSelectedCard = cardView;
        currentSelectedCard.SetSelected(true);
        placeablePoses = GetPlaceablePoses(currentSelectedCard.Card);   //카드마다 배치 가능 타일이 다를 수 있음
        ShowTargetVisuals();                         //화살 시작점·미리보기를 새 카드 기준으로 교체
    }

    private Vector3 GetCardWorldPosition(CardView cardView)
    {
        RectTransform rect = cardView.GetComponent<RectTransform>();
        Vector3 screenPos = rect.TransformPoint(rect.rect.center);             //Overlay 캔버스라 화면 좌표 (피벗이 아니라 카드 중심)
        screenPos.z = Mathf.Abs(Camera.main.transform.position.z);             //월드 z=0 평면
        return Camera.main.ScreenToWorldPoint(screenPos);
    }

    private void ResetSelectMode()
    {
        if (currentSelectedCard != null)
            currentSelectedCard.SetSelected(false);

        if (heroPreview != null)
            Destroy(heroPreview.gameObject);
        heroPreview = null;
        arrowView.gameObject.SetActive(false);

        currentSelectedCard = null;
        isDragMode = false;
        dropRequested = false;
        Interactions.Instance.IsCardTargetMode = false;
        VisualGridCreator.Instance.RemoveVisualGridById(gameObject.GetInstanceID());
    }

    private IEnumerator DrawCard()
    {
        Card card = drawPile.Draw();
        hand.Add(card);
        CardView cardView = CardViewCreator.Instance.CreateCardView(card, drawPilePoint, handTransform);
        SoundSystem.Instance.PlaySound(DrawSoundId);
        yield return handView.AddCard(cardView);
    }

    private IEnumerator AddHeroToHandRoutine(HeroData heroData)
    {
        Card card = new(new Hero(heroData));
        hand.Add(card);
        CardView cardView = CardViewCreator.Instance.CreateCardView(card, drawPilePoint, handTransform);
        yield return handView.AddCard(cardView);
    }

    private IEnumerator ReturnCardToHandRoutine(Card card)
    {
        discardPile.Remove(card);
        hand.Add(card);
        CardView cardView = CardViewCreator.Instance.CreateCardView(card, discardPilePoint, handTransform);
        yield return handView.AddCard(cardView);
    }

    private IEnumerator DiscardCard(Card card, CardView cardView)
    {
        discardPile.Add(card);
        if (cardView == null) yield break;

        cardView.transform.DOScale(Vector3.zero, discardDuration);
        Tween tween = cardView.transform.DOMove(discardPilePoint.position, discardDuration);
        yield return tween.WaitForCompletion();
        Destroy(cardView.gameObject);
    }

    //치트 모드: 지정 카드를 드로우 더미 맨 위로 (덱에 없으면 무시, 나머지는 기존 셔플 순서 = 랜덤). 올린 카드 수를 반환
    private int MoveCheatCardsToTop()
    {
        int insertIndex = 0;
        foreach (string name in CheatDrawNames)
        {
            int index = drawPile.FindIndex(c => c.Title == name);
            if (index < 0) continue;

            Card card = drawPile[index];
            drawPile.RemoveAt(index);
            drawPile.Insert(insertIndex++, card);
        }
        return insertIndex;
    }

    //Performers
    private IEnumerator DrawCardsGAPerformer(DrawCardsGA drawCardsGA)
    {
        int actualAmount = Mathf.Min(drawCardsGA.Amount, drawPile.Count);

        for (int i = 0; i < actualAmount; i++)
            yield return DrawCard();
    }

    private IEnumerator PlayCardGAPerformer(PlayCardGA playCardGA)
    {
        Card card = playCardGA.Card;
        hand.Remove(card);
        CardView cardView = handView.RemoveCard(card);
        yield return DiscardCard(card, cardView);

        if (!FreePlacement)
        {
            int cost = GetPlayCost(card);
            if (cost < card.APCost) discountsLeft--;
            SpendAPGA spendAPGA = new(cost);
            ActionSystem.Instance.AddReaction(spendAPGA);
        }

        //선택 타일에 용병 배치
        TokenSystem.Instance.Main.AddHero(card.Unit, playCardGA.TargetPos);
        SoundSystem.Instance.PlaySound(PlaceSoundId);

        //공용 트리 속도 훈련: 남은 횟수만큼 배치되는 영웅 속도 +1 (자동 전투 전이라 이번 라운드부터 반영)
        if (speedBoostsLeft > 0 && TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos) is HeroView placedHero)
        {
            placedHero.ModifyStat(StatType.SPEED, placedSpeedBonus);
            speedBoostsLeft--;
        }

        if (HeroSystem.Instance.CurrentHero == null)
            HeroSystem.Instance.CurrentHero = TokenSystem.Instance.API.GetTokenByPosition(playCardGA.TargetPos) as HeroView;
    }

    //Reactions
    //전투 시작 시에만 드로우 (턴 시작 드로우 없음, 이후 드로우는 카드 뽑기 버튼)
    private void StartBattlePreReaction(TurnGA turnGA)
    {
        if (turnGA.Type != TurnType.StartBattle) return;

        GameSystem game = GameSystem.Instance;
        discountsLeft = game.GetGrowthBonus(GrowthNodeType.PLACEMENT_DISCOUNT);
        speedBoostsLeft = game.GetGrowthBonus(GrowthNodeType.PLACED_HERO_SPEED);

        int drawAmount = startDrawAmount + game.GetGrowthBonus(GrowthNodeType.START_DRAW);   //공용 트리 준비된 손
        if (game.TutorialBattle != null)
            drawAmount = game.TutorialBattle.StartDrawAmount;   //튜토리얼: 시나리오 고정 장수 (치트·공용 트리 무시)
        else if (CheatSystem.Instance != null && CheatSystem.Instance.IsCheatMode)
            drawAmount = Mathf.Max(drawAmount, MoveCheatCardsToTop());   //고정 카드는 드로우 장수를 넘어도 전부 포함

        DrawCardsGA drawCardsGA = new(drawAmount);
        ActionSystem.Instance.AddReaction(drawCardsGA);
    }
}
