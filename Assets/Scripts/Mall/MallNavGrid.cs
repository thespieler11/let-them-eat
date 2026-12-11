using System.Collections.Generic;
using UnityEngine;

namespace LetThemEat.Mall
{
    /// <summary>
    /// Fast 2D BFS Flow-Field over the procedural shopping mall so 1,000+ zombies
    /// intelligently navigate concourses and funnel straight into store doorways to trap the player!
    /// </summary>
    public class MallNavGrid
    {
        public readonly int Width;
        public readonly int Height;
        public readonly float CellSize;
        public readonly float OriginX;
        public readonly float OriginZ;

        private readonly bool[] _blocked;
        private readonly int[] _dist;
        private readonly Vector2[] _flow;
        private readonly Queue<int> _queue = new Queue<int>(4096);

        public MallNavGrid(MallGenerator mall, float cellSize = 2.4f)
        {
            CellSize = cellSize;
            float span = mall.HalfExtent * 2f;
            Width = Mathf.CeilToInt(span / cellSize);
            Height = Mathf.CeilToInt(span / cellSize);
            OriginX = -mall.HalfExtent;
            OriginZ = -mall.HalfExtent;

            int count = Width * Height;
            _blocked = new bool[count];
            _dist = new int[count];
            _flow = new Vector2[count];

            for (int gz = 0; gz < Height; gz++)
            {
                for (int gx = 0; gx < Width; gx++)
                {
                    float wx = OriginX + (gx + 0.5f) * CellSize;
                    float wz = OriginZ + (gz + 0.5f) * CellSize;
                    bool isWall = false;
                    for (int i = 0; i < mall.Walls.Count; i++)
                    {
                        if (mall.Walls[i].IsLowObstacle) continue;
                        if (mall.Walls[i].BlocksAtHeight(0.5f) && mall.Walls[i].ContainsXZ(wx, wz, 0.35f))
                        {
                            isWall = true;
                            break;
                        }
                    }
                    _blocked[gz * Width + gx] = isWall;
                }
            }
        }

        public void RebuildFlowField(Vector3 targetWorldPos)
        {
            int count = Width * Height;
            for (int i = 0; i < count; i++) _dist[i] = int.MaxValue;

            int tx = WorldToGridX(targetWorldPos.x);
            int tz = WorldToGridZ(targetWorldPos.z);
            int startIdx = tz * Width + tx;

            _queue.Clear();
            _dist[startIdx] = 0;
            _queue.Enqueue(startIdx);

            while (_queue.Count > 0)
            {
                int cur = _queue.Dequeue();
                int cx = cur % Width;
                int cz = cur / Width;
                int nextDist = _dist[cur] + 1;

                TryEnqueue(cx + 1, cz, nextDist);
                TryEnqueue(cx - 1, cz, nextDist);
                TryEnqueue(cx, cz + 1, nextDist);
                TryEnqueue(cx, cz - 1, nextDist);
            }

            // Compute smooth flow vectors pointing downhill toward the player
            for (int gz = 0; gz < Height; gz++)
            {
                for (int gx = 0; gx < Width; gx++)
                {
                    int idx = gz * Width + gx;
                    if (_blocked[idx])
                    {
                        _flow[idx] = Vector2.zero;
                        continue;
                    }

                    int bestD = _dist[idx];
                    float vx = 0f, vz = 0f;
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            int nx = gx + dx, nz = gz + dz;
                            if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) continue;
                            int nIdx = nz * Width + nx;
                            if (_blocked[nIdx]) continue;
                            if (_dist[nIdx] < bestD)
                            {
                                bestD = _dist[nIdx];
                                vx = dx;
                                vz = dz;
                            }
                        }
                    }

                    float len = Mathf.Sqrt(vx * vx + vz * vz);
                    _flow[idx] = len > 0.001f ? new Vector2(vx / len, vz / len) : Vector2.zero;
                }
            }
        }

        private void TryEnqueue(int gx, int gz, int d)
        {
            if (gx < 0 || gx >= Width || gz < 0 || gz >= Height) return;
            int idx = gz * Width + gx;
            if (_blocked[idx] || _dist[idx] <= d) return;
            _dist[idx] = d;
            _queue.Enqueue(idx);
        }

        public Vector2 SampleFlow(float wx, float wz)
        {
            int gx = WorldToGridX(wx);
            int gz = WorldToGridZ(wz);
            return _flow[gz * Width + gx];
        }

        private int WorldToGridX(float wx) => Mathf.Clamp(Mathf.FloorToInt((wx - OriginX) / CellSize), 0, Width - 1);
        private int WorldToGridZ(float wz) => Mathf.Clamp(Mathf.FloorToInt((wz - OriginZ) / CellSize), 0, Height - 1);
    }
}
