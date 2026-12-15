using System.Collections.Generic;
using TreeClimb;

public sealed class BoomluisteraarCollectibleProvider : IClimbCollectibleProvider
{
    private readonly ProgressionManager progressionManager;

    private readonly Dictionary<string, List<int>> scoreHistory = new();


    public BoomluisteraarCollectibleProvider(ProgressionManager progressionManager)
    {
        this.progressionManager = progressionManager;
    }


    public ClimbCollectiblePool GetPool(string treeId)
    {
        List<string> collectibleIds =
            StaticVariables.GetCollectibleIdsByTree(treeId);

        List<ClimbCollectible> items = new();


        foreach (string id in collectibleIds)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            items.Add(new ClimbCollectible
            {
                Id = id,

                Owned = progressionManager.CollectibleIsUnlocked(id),

                Eligible = true,

                DisplayName = StaticVariables.GetCollectibleName(id)
            });
        }


        IReadOnlyList<int> scores = GetScores(treeId);

        int previousBest = scores.Count > 0 ? scores[0] : -1;

        return new ClimbCollectiblePool
        {
            Items = items,

            PreviousBest = previousBest,

            AllowRepeatsWhenComplete = false
        };

        /*
        return new ClimbCollectiblePool
        {
            Items = items,

            PreviousBest = previousBest,

            AllowRepeatsWhenComplete = false,

            Milestones = new[] { 100 },

            FirstChance = 1f,

            RepeatChance = 1f
        };
        */
    }

    public IReadOnlyList<int> GetScores(string treeId)
    {
        if (scoreHistory.TryGetValue(treeId, out List<int> scores))
        {
            return scores;
        }

        return System.Array.Empty<int>();
    }

    public void RecordScore(string treeId, int score)
    {
        if (!scoreHistory.TryGetValue(treeId, out List<int> scores))
        {
            scores = new List<int>();

            scoreHistory.Add(treeId, scores);
        }

        scores.Add(score);

        scores.Sort((a, b) => b.CompareTo(a));

        if (scores.Count > 10)
        {
            scores.RemoveRange(10, scores.Count - 10);
        }
    }
}