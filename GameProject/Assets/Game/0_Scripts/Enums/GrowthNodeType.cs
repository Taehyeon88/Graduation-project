//공용 트리 노드 효과 종류 — 각 적용 지점이 GameSystem.GetGrowthBonus로 조회 (노드 에셋이 정수로 저장하므로 값 고정, 확장만)
public enum GrowthNodeType
{
    NONE = 0,                 //효과 준비 중 (구매 불가)
    CAPTAIN_HEALTH = 1,       //용병대장 체력
    RETALIATE_DAMAGE = 2,     //응수 피해 (용병대장 공격력)
    FREE_DRAW = 3,            //전투당 무료 카드 뽑기 횟수
    PLACEMENT_DISCOUNT = 4,   //전투당 카드 배치 AP −1 횟수 (최소 1)
    START_DRAW = 5,           //시작 드로우 장수
    MAX_AP = 6,               //최대 AP
    HERO_CRITICAL = 7,        //영웅 치명타 확률 (%)
    PLACED_HERO_HEALTH = 8,   //카드로 배치되는 영웅 체력 (가지의 역할 영웅만)
    PLACED_HERO_SPEED = 9,    //카드로 배치될 때 속도 +1, 전투당 횟수
    CRITICAL_DAMAGE = 10,     //치명타 추가 피해 비율 (%p)
    HERO_DAMAGE = 11,         //영웅 공격력 (가지의 역할 영웅만)
    DAGGER_DAMAGE = 12,       //날카로운 단도 피해
    DAGGER_USES = 13,         //날카로운 단도 전투당 횟수
    FLAG_DAMAGE = 14,         //영웅이 적 깃발에 주는 피해 +1, 전투당 횟수
    DECK_SLOT = 15,           //덱 선택 슬롯
    ROLE_SPEED = 16,          //영웅 속도 (가지의 역할 영웅만)
    RETALIATE_UNLOCK = 17,    //아군 깃발 응수 해금
    HEAL_PRAYER = 18,         //회복 기도: 전투당 발동 횟수
    SHADOW_STEP = 19,         //매복자: 빠른 발이 실패해도 얻는 속도
    REORGANIZE = 20,          //쌍검사: 라운드 종료 시 속도가 낮으면 얻는 속도
    VANGUARD_BANNER = 21,     //덱에서 기본 속도가 가장 높은 영웅이 얻는 속도
    DEVOTION_REWARD = 22,     //축복자: 사망 시 얻는 AP
    LAST_PRAYER = 23,         //기도승: 사망 시 아군마다 덜 회수하는 속도
    SACRIFICE_RELIC = 24,     //희생 영웅 사망 시 카드를 뽑을 더미로, 전투당 횟수
    VANGUARD_SHIELD = 25,     //방패병: 배치 시 같은 줄 정면의 가장 가까운 적이 잃는 공격력
    RETALIATE_BREATH = 26,    //응수 발동 시 깃발 회복, 전투당 횟수
    GUARDIAN_OATH = 27,       //체력이 바닥인 영웅의 피해 무효, 전투당 횟수
    GATE_DEFENSE = 28,        //수문장: 요새화로 처음 체력을 얻을 때 얻는 공격력
    CHARGE_ASSAULT = 29,      //기병: 배치 시 맹공 즉시 발동 횟수
    EMERGENCY_SUPPLY = 30     //깃발 체력이 절반 이하가 되면 얻는 AP (전투당 1회)
}
