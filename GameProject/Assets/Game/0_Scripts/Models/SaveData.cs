using System;
using System.Collections.Generic;

//저장 파일의 직렬화용 데이터 (SaveSystem이 GameSystem 상태와 변환). 데이터 에셋은 Id·Code·이름으로 참조하고, 값 없음은 -1
[Serializable]
public class SaveData
{
    public int version;
    public int treeVersion;         //공용 트리 구성 버전 (없으면 0)
    public int stars;
    public int insignias;
    public int stageLevel;          //대장이 서 있는 스테이지 번호 (마지막으로 클리어한 스테이지)
    public string currentStructure; //그 스테이지의 구조물 에셋 이름 (없으면 빈 문자열)
    public List<SavedHero> deck = new();
    public List<SavedPromotion> promotions = new();
    public List<SavedNode> nodes = new();
    public List<SavedStage> stages = new();
}

[Serializable]
public class SavedHero
{
    public int heroId;
    public int rumorId = -1;
}

[Serializable]
public class SavedPromotion
{
    public int heroId;
    public int level;
    public int healthBonus;
    public int[] baseTraitIds;   //칸별 원래 특성 Id (빈 칸 -1)
    public bool[] enhanced;
}

[Serializable]
public class SavedNode
{
    public string code;
    public int level;
}

[Serializable]
public class SavedStage
{
    public string structure;     //구조물 에셋 이름
    public bool cleared;
    public bool insigniaGiven;
    public bool[] stars;
    public int[] lastSelection;  //지난 선택 = 덱 인덱스
}
