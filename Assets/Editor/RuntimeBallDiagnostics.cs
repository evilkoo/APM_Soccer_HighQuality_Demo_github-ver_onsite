using System.Linq;
using UnityEditor;
using UnityEngine;

public static class RuntimeBallDiagnostics
{
    public static void Execute()
    {
        var gm = GameManager.Instance;
        var shooter = Object.FindObjectOfType<BallShooter>();
        var npc = Object.FindObjectOfType<NpcFootballer>();
        var balls = Object.FindObjectsOfType<Ball>();
        var missZone = Object.FindObjectOfType<MissZone>();

        Debug.Log($"[RuntimeBallDiagnostics] playMode={EditorApplication.isPlaying} gmInstance={(gm != null ? gm.name : "null")} gmState={(gm != null ? gm.state.ToString() : "null")} timeRemaining={(gm != null ? gm.timeRemaining.ToString("F2") : "null")}");

        if (shooter != null)
        {
            var spawn = shooter.spawnPoint;
            var goal = shooter.goalCenter;
            Debug.Log(
                $"[RuntimeBallDiagnostics] shooter={shooter.name} spawn={(spawn != null ? spawn.name : "null")} spawnPos={(spawn != null ? spawn.position.ToString("F3") : "null")} goal={(goal != null ? goal.name : "null")} goalPos={(goal != null ? goal.position.ToString("F3") : "null")} spreadX={shooter.originSpreadX:F2} spreadZ={shooter.originSpreadZ:F2} tutFlight={shooter.tutorialFlightTime:F2} basicFlight={shooter.basicFlightTime:F2} finalFlight={shooter.finalFlightTime:F2}");
        }
        else
        {
            Debug.Log("[RuntimeBallDiagnostics] shooter=null");
        }

        if (npc != null)
            Debug.Log($"[RuntimeBallDiagnostics] npc={npc.name} pos={npc.transform.position.ToString("F3")} foot={npc.FootWorldPos.ToString("F3")}");
        else
            Debug.Log("[RuntimeBallDiagnostics] npc=null");

        if (missZone != null)
            Debug.Log($"[RuntimeBallDiagnostics] missZone={missZone.name} pos={missZone.transform.position.ToString("F3")}");
        else
            Debug.Log("[RuntimeBallDiagnostics] missZone=null");

        Debug.Log($"[RuntimeBallDiagnostics] ballCount={balls.Length}");
        foreach (var ball in balls.Take(8))
        {
            var rb = ball.GetComponent<Rigidbody>();
            Debug.Log($"[RuntimeBallDiagnostics] ball={ball.name} pos={ball.transform.position.ToString("F3")} vel={(rb != null ? rb.velocity.ToString("F3") : "null")}");
        }
    }
}
