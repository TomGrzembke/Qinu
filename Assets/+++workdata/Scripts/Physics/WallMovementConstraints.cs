using System.Collections.Generic;
using UnityEngine;

/// <summary>Stores active collider contact normals and applies wall constraints to cursor and velocity vectors.</summary>
public sealed class WallMovementConstraints
{
    readonly Dictionary<Collider2D, List<Vector2>> normalsByCollider = new();
    readonly Dictionary<Collider2D, float> expiryTimes = new();
    readonly List<Collider2D> expiredColliders = new();

    public bool IsAtWall => normalsByCollider.Count > 0;

    public void UpdateCollision(Collision2D collision)
    {
        if (collision.contactCount == 0) return;

        List<Vector2> contactNormals = new(collision.contactCount);
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;
            if (normal.sqrMagnitude <= Mathf.Epsilon) continue;

            contactNormals.Add(normal.normalized);
        }

        if (contactNormals.Count == 0) return;

        normalsByCollider[collision.collider] = contactNormals;
        expiryTimes[collision.collider] = float.PositiveInfinity;
    }

    public void MarkColliderExited(Collider2D collider, float expiryTime)
    {
        if (!normalsByCollider.ContainsKey(collider)) return;

        expiryTimes[collider] = expiryTime;
    }

    public void RemoveExpired(float currentTime)
    {
        expiredColliders.Clear();

        foreach (KeyValuePair<Collider2D, float> entry in expiryTimes)
        {
            if (entry.Key && currentTime < entry.Value) continue;
            expiredColliders.Add(entry.Key);
        }

        foreach (Collider2D collider in expiredColliders)
        {
            normalsByCollider.Remove(collider);
            expiryTimes.Remove(collider);
        }
    }

    public void Clear()
    {
        normalsByCollider.Clear();
        expiryTimes.Clear();
        expiredColliders.Clear();
    }

    public Vector2 ProjectOutOfWalls(Vector2 vector)
    {
        if (!IsAtWall) return vector;
        if (IsAllowed(vector)) return vector;

        Vector2 bestCandidate = Vector2.zero;
        float smallestChange = vector.sqrMagnitude;

        foreach (List<Vector2> normals in normalsByCollider.Values)
        {
            foreach (Vector2 normal in normals)
            {
                Vector2 tangent = Vector2.Perpendicular(normal);
                Vector2 candidate = Vector2.Dot(vector, tangent) * tangent;
                if (!IsAllowed(candidate)) continue;

                float change = (candidate - vector).sqrMagnitude;
                if (change >= smallestChange) continue;

                smallestChange = change;
                bestCandidate = candidate;
            }
        }

        return bestCandidate;
    }

    public float GetCursorDistanceMultiplier(Vector2 playerToCursor, float headOnMultiplier, float parallelMultiplier)
    {
        if (playerToCursor.sqrMagnitude <= Mathf.Epsilon) return headOnMultiplier;

        float strongestApproach = 0f;
        Vector2 cursorDirection = playerToCursor.normalized;

        foreach (List<Vector2> normals in normalsByCollider.Values)
        {
            foreach (Vector2 normal in normals)
            {
                float approach = Mathf.Max(0f, Vector2.Dot(cursorDirection, -normal));
                strongestApproach = Mathf.Max(strongestApproach, approach);
            }
        }

        return Mathf.Lerp(parallelMultiplier, headOnMultiplier, strongestApproach);
    }

    bool IsAllowed(Vector2 vector)
    {
        const float inwardTolerance = 0.0001f;

        foreach (List<Vector2> normals in normalsByCollider.Values)
        {
            foreach (Vector2 normal in normals)
            {
                if (Vector2.Dot(vector, -normal) > inwardTolerance) return false;
            }
        }

        return true;
    }
}
