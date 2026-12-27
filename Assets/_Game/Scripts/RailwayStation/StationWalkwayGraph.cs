using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.RailwayStation.Runtime
{
    /// <summary>
    /// Runtime bidirectional pedestrian & NPC navigation graph covering Forecourt, Concourse,
    /// Platform 1, Island Platform 2/3, Platform 4, East & West Foot Over Bridges (FOBs),
    /// all 6 staircases, and all 6 platform end ramps.
    /// </summary>
    public class StationWalkwayGraph : MonoBehaviour
    {
        [Serializable]
        public class WalkwayNode
        {
            public string Id;
            public Vector3 Position;
            /// <summary>0 = Forecourt/Concourse, 1 = PF1, 2 = PF2/3, 4 = PF4, 10 = FOB Bridge/Stairs.</summary>
            public int ZoneTag;
            public int[] Neighbors;
        }

        public List<WalkwayNode> Nodes = new List<WalkwayNode>();

        public int AddNode(string id, Vector3 pos, int zoneTag)
        {
            Nodes.Add(new WalkwayNode { Id = id, Position = pos, ZoneTag = zoneTag, Neighbors = Array.Empty<int>() });
            return Nodes.Count - 1;
        }

        public void Connect(int a, int b)
        {
            if (a < 0 || b < 0 || a >= Nodes.Count || b >= Nodes.Count || a == b) return;
            AddNeighbor(Nodes[a], b);
            AddNeighbor(Nodes[b], a);
        }

        private static void AddNeighbor(WalkwayNode n, int target)
        {
            if (n.Neighbors == null) { n.Neighbors = new[] { target }; return; }
            for (int i = 0; i < n.Neighbors.Length; i++)
                if (n.Neighbors[i] == target) return;
            var arr = new int[n.Neighbors.Length + 1];
            Array.Copy(n.Neighbors, arr, n.Neighbors.Length);
            arr[n.Neighbors.Length] = target;
            n.Neighbors = arr;
        }

        public int FindNearestNode(Vector3 worldPos)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < Nodes.Count; i++)
            {
                float sq = (Nodes[i].Position - worldPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        public Vector3 GetRandomPlatformPoint(int platformZone)
        {
            var matches = new List<int>();
            for (int i = 0; i < Nodes.Count; i++)
                if (Nodes[i].ZoneTag == platformZone) matches.Add(i);
            if (matches.Count == 0) return new Vector3(0f, 0.95f, -5.0f);
            return Nodes[matches[UnityEngine.Random.Range(0, matches.Count)]].Position;
        }

        /// <summary>Shortest walkable waypoint path (BFS) between any two world positions across platforms & FOBs.</summary>
        public List<Vector3> GetPath(Vector3 startPos, Vector3 endPos)
        {
            var result = new List<Vector3>();
            int startIdx = FindNearestNode(startPos);
            int endIdx = FindNearestNode(endPos);
            if (startIdx < 0 || endIdx < 0) return result;
            return GetNodePath(startIdx, endIdx);
        }

        public List<Vector3> GetPathBetweenPlatforms(int fromZone, int toZone)
        {
            int startIdx = -1, endIdx = -1;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (startIdx < 0 && Nodes[i].ZoneTag == fromZone) startIdx = i;
                if (endIdx < 0 && Nodes[i].ZoneTag == toZone) endIdx = i;
            }
            if (startIdx < 0 || endIdx < 0) return new List<Vector3>();
            return GetNodePath(startIdx, endIdx);
        }

        private List<Vector3> GetNodePath(int startIdx, int endIdx)
        {
            var path = new List<Vector3>();
            int n = Nodes.Count;
            int[] prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -1;

            var q = new Queue<int>();
            q.Enqueue(startIdx);
            prev[startIdx] = startIdx;

            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                if (cur == endIdx) break;
                var neigh = Nodes[cur].Neighbors;
                if (neigh == null) continue;
                for (int i = 0; i < neigh.Length; i++)
                {
                    int nxt = neigh[i];
                    if (nxt >= 0 && nxt < n && prev[nxt] == -1)
                    {
                        prev[nxt] = cur;
                        q.Enqueue(nxt);
                    }
                }
            }

            if (prev[endIdx] == -1) return path;
            for (int cur = endIdx; cur != startIdx; cur = prev[cur])
                path.Add(Nodes[cur].Position);
            path.Add(Nodes[startIdx].Position);
            path.Reverse();
            return path;
        }

        private void OnDrawGizmosSelected()
        {
            if (Nodes == null) return;
            for (int i = 0; i < Nodes.Count; i++)
            {
                var node = Nodes[i];
                Gizmos.color = node.ZoneTag == 10 ? Color.cyan : Color.green;
                Gizmos.DrawSphere(node.Position + Vector3.up * 0.25f, 0.35f);
                if (node.Neighbors == null) continue;
                Gizmos.color = new Color(0.2f, 1f, 0.65f, 0.85f);
                for (int j = 0; j < node.Neighbors.Length; j++)
                {
                    int nb = node.Neighbors[j];
                    if (nb > i && nb < Nodes.Count)
                        Gizmos.DrawLine(node.Position + Vector3.up * 0.25f, Nodes[nb].Position + Vector3.up * 0.25f);
                }
            }
        }
    }
}
