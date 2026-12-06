public class EnemyAIStepGA : GameAction
{
    public EnemyAIStep Step { get; private set; }

    public EnemyAIStepGA(EnemyAIStep step)
    {
        Step = step;
    }
}
