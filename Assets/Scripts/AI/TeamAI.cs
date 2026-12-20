using UnityEngine;

namespace MazenFootball
{
    /// <summary>
    /// Formation positioning, pressing, CPU ball-carrier decisions and goalkeeper AI.
    /// This is a readable foundation, not a finished PLS/DLS brain: production
    /// tuning needs playtesting, difficulty curves and animation-aware decisions.
    /// </summary>
    public static class TeamAI
    {
        public static void Update(MatchManager match, float dt)
        {
            for (int team = 0; team < 2; team++)
            {
                bool teamHasBall = match.Ball.Owner != null && match.Ball.Owner.TeamIndex == team;
                bool ballLoose = match.Ball.Owner == null;
                PlayerController closestToBall = match.ClosestPlayer(team, match.Ball.transform.position, true);
                PlayerController presser = match.PressingPlayer != null && match.PressingPlayer.TeamIndex == team
                    ? match.PressingPlayer : closestToBall;

                foreach (PlayerController player in match.Players[team])
                {
                    if (player == match.ControlledPlayer) continue;
                    if (player.IsGoalkeeper)
                    {
                        UpdateGoalkeeper(match, player, dt);
                        continue;
                    }
                    if (match.Ball.Owner == player)
                    {
                        if (team != match.HumanTeam) UpdateCpuBallCarrier(match, player, dt);
                        continue;
                    }

                    Vector3 target = FormationTarget(match, player, teamHasBall);
                    bool sprint = false;

                    if (ballLoose && player == closestToBall)
                    {
                        target = match.Ball.transform.position + match.Ball.Body.velocity * 0.25f;
                        sprint = true;
                    }
                    else if (!teamHasBall && match.Ball.Owner != null && player == presser)
                    {
                        // Press the carrier, aiming slightly goal-side.
                        Vector3 carrier = match.Ball.Owner.transform.position;
                        target = carrier + new Vector3(-match.AttackSign[team] * 0.8f, 0f, 0f);
                        sprint = true;
                        if (team != match.HumanTeam) TryCpuTackle(match, player, dt);
                    }
                    else if (teamHasBall && player.Role == PlayerRole.Forward)
                    {
                        target += new Vector3(match.AttackSign[team] * 7f, 0f, Mathf.Sign(player.HomePosition.z) * 2f);
                        sprint = true;
                    }

                    player.MoveToward(target, sprint, ballLoose && player == closestToBall ? 0.25f : 0.7f);
                }
            }
        }

        private static Vector3 FormationTarget(MatchManager match, PlayerController player, bool teamHasBall)
        {
            Vector3 target = player.HomePosition;
            target.x += match.Ball.transform.position.x * 0.16f;
            target.z += match.Ball.transform.position.z * 0.07f;
            if (teamHasBall) target.x += match.AttackSign[player.TeamIndex] * 3.5f;
            else target.x -= match.AttackSign[player.TeamIndex] * 2.5f;
            target.x = Mathf.Clamp(target.x, -51f, 51f);
            target.z = Mathf.Clamp(target.z, -32f, 32f);
            return target;
        }

        private static void UpdateCpuBallCarrier(MatchManager match, PlayerController player, float dt)
        {
            match.CpuDecisionTimer -= dt;
            Vector3 goal = match.TargetGoal(player.TeamIndex);
            float distanceToGoal = Vector3.Distance(player.transform.position, goal);
            PlayerController nearestDefender = match.ClosestPlayer(1 - player.TeamIndex, player.transform.position, true);
            float pressure = nearestDefender != null
                ? Vector3.Distance(player.transform.position, nearestDefender.transform.position) : 99f;

            if (match.CpuDecisionTimer <= 0f)
            {
                match.CpuDecisionTimer = Random.Range(0.7f, 1.4f);
                if (distanceToGoal < 25f && Random.value < 0.75f)
                {
                    match.ExecuteShoot(player, Random.Range(0.55f, 0.9f), Random.Range(-0.7f, 0.7f));
                    return;
                }
                if (pressure < 4.5f || Random.value < 0.35f)
                {
                    match.ExecutePass(player, Random.value < 0.3f, Vector2.zero);
                    return;
                }
            }

            Vector3 target = goal;
            if (nearestDefender != null && pressure < 6f)
            {
                Vector3 away = player.transform.position - nearestDefender.transform.position;
                target += new Vector3(0f, 0f, Mathf.Sign(away.z == 0 ? 1f : away.z) * 7f);
            }
            player.MoveToward(target, pressure > 7f, 0.3f);
        }

        private static void TryCpuTackle(MatchManager match, PlayerController player, float dt)
        {
            if (match.Ball.Owner == null || match.Ball.Owner.TeamIndex == player.TeamIndex) return;
            float distance = Vector3.Distance(player.transform.position, match.Ball.Owner.transform.position);
            if (distance < 1.7f && Random.value < dt * 1.6f)
                match.AttemptTackle(player);
        }

        private static void UpdateGoalkeeper(MatchManager match, PlayerController keeper, float dt)
        {
            Vector3 ownGoal = match.OwnGoal(keeper.TeamIndex);
            Vector3 ballPos = match.Ball.transform.position;
            float sign = match.AttackSign[keeper.TeamIndex];

            // Come out for a loose ball close to goal.
            if (match.Ball.Owner == null && Vector3.Distance(keeper.transform.position, ballPos) < 9f
                && Mathf.Sign(ballPos.x - ownGoal.x) == sign)
            {
                keeper.MoveToward(ballPos, true, 0.3f);
                return;
            }

            float depth = Mathf.Clamp(6f - Mathf.Abs(ballPos.x - ownGoal.x) * 0.045f, 1.2f, 5.5f);
            Vector3 target = new Vector3(ownGoal.x + sign * depth, 0f, Mathf.Clamp(ballPos.z * 0.55f, -3.4f, 3.4f));
            keeper.MoveToward(target, false, 0.25f);
            keeper.Face(ballPos - keeper.transform.position);

            // Save: loose ball travelling toward goal and within reach.
            if (match.Ball.Owner == null && !match.Ball.Body.isKinematic)
            {
                Vector3 velocity = match.Ball.Body.velocity;
                bool towardGoal = Mathf.Sign(velocity.x) == -sign && Mathf.Abs(velocity.x) > 6f;
                float distance = Vector3.Distance(keeper.transform.position + Vector3.up, ballPos);
                if (towardGoal && distance < 2.1f && ballPos.y < 2.6f)
                {
                    float side = Mathf.Sign(ballPos.z - keeper.transform.position.z);
                    if (side == 0f) side = Random.value < 0.5f ? -1f : 1f;
                    keeper.Animator?.PlaySave(side);
                    Vector3 deflect = new Vector3(sign * Random.Range(7f, 12f), Random.Range(2f, 5f), side * Random.Range(7f, 13f));
                    match.Ball.Deflect(deflect, keeper.TeamIndex);
                    match.OnGoalkeeperSave(keeper);
                }
            }
        }
    }
}
