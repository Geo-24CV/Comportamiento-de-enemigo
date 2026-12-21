using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    private enum State { Patrol, Chase, Return }

    [Header("Estado actual (solo para ver)")]
    [SerializeField] private State state = State.Patrol;

    [Header("Patrulla")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private float speed = 3f;

    [Header("Persecución")]
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private float minDistance = 1.5f;

    [Header("Detección")]
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private float detectionRange = 8f;

    [Header("Abandono de la persecución")]
    [SerializeField] private float maxDistanceFromPatrol = 6f;

    private Vector3 target;
    private Vector3 returnPoint;

    private void Start()
    {
        target = posB.position;
    }

    private void Update()
    {
        switch (state)
        {
            case State.Patrol:
                PingPong();
                if (Looking()) state = State.Chase;
                break;

            case State.Chase:
                if (SqrDistanceToPatrolArea() > maxDistanceFromPatrol * maxDistanceFromPatrol)
                {
                    returnPoint = ClosestPointOnPatrol(transform.position);
                    state = State.Return;
                }
                else
                {
                    Follower();
                }
                break;

            case State.Return:
                ReturnToPatrol();
                break;
        }
    }

    private void PingPong()
    {
        FaceTowards(target);

        transform.position = Vector3.MoveTowards(
            transform.position, target, speed * Time.deltaTime);

        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < .001f)
            target = (target == posB.position) ? posA.position : posB.position;
    }

    private void Follower()
    {
        if (targetCharacter == null) return;

        // Destino a la altura del enemigo para que no suba ni baje
        Vector3 dest = new Vector3(targetCharacter.position.x,
                                   transform.position.y,
                                   targetCharacter.position.z);

        FaceTowards(dest);

        Vector3 direction = dest - transform.position;

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position, dest, speed * Time.deltaTime);
        }
    }

    private void ReturnToPatrol()
    {
        FaceTowards(returnPoint);

        transform.position = Vector3.MoveTowards(
            transform.position, returnPoint, speed * Time.deltaTime);

        if ((returnPoint - transform.position).sqrMagnitude < .001f)
            state = State.Patrol; // llegó: reanuda PingPong()
    }

    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toPlayer = targetCharacter.position - transform.position;
        toPlayer.y = 0f;

        float sqrDist = toPlayer.sqrMagnitude;

        if (sqrDist < 0.0001f) return true;
        if (sqrDist > detectionRange * detectionRange) return false;

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        flatForward.Normalize();

        float threshold = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);
        return Vector3.Dot(flatForward, toPlayer.normalized) >= threshold;
    }

    // Punto del segmento A-B más cercano a un punto p
    private Vector3 ClosestPointOnPatrol(Vector3 p)
    {
        Vector3 a = posA.position;
        Vector3 ab = posB.position - a;

        if (ab.sqrMagnitude < 0.0001f) return a;

        float t = Vector3.Dot(p - a, ab) / ab.sqrMagnitude;
        t = Mathf.Clamp01(t); // limita al segmento: entre 0 (A) y 1 (B)
        return a + ab * t;
    }

    private float SqrDistanceToPatrolArea()
    {
        Vector3 closest = ClosestPointOnPatrol(transform.position);
        return (transform.position - closest).sqrMagnitude;
    }

    private void FaceTowards(Vector3 destination)
    {
        Vector3 dir = destination - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    private void OnDrawGizmosSelected()
    {
        // Campo de visión
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        float half = viewAngle * 0.5f;
        Vector3 left = Quaternion.Euler(0, -half, 0) * transform.forward;
        Vector3 right = Quaternion.Euler(0, half, 0) * transform.forward;
        Gizmos.DrawRay(transform.position, left * detectionRange);
        Gizmos.DrawRay(transform.position, right * detectionRange);

        // Ruta de patrulla y límite de territorio
        if (posA != null && posB != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(posA.position, posB.position);
            Gizmos.DrawWireSphere(posA.position, maxDistanceFromPatrol);
            Gizmos.DrawWireSphere(posB.position, maxDistanceFromPatrol);
        }
    }
}