using System.Collections.Generic;
using UnityEngine;

namespace LetThemEat.Mall
{
    /// <summary>
    /// Fast 2-Floor BFS Flow-Field over the procedural shopping mall (Floor 1 concourses, stores,
    /// Circular Rotundas + Floor 2 mezzanine, corridor-perimeter walkways & rotunda ring balconies
    /// linked at all escalators) so 1,000+ Romero zombies navigate cleanly across both stories!
    /// </summary>
    public class MallNavGrid
    {
        public readonly int Width;
        public readonly int Height;
        public readonly float CellSize;
        public readonly float OriginX;
        public readonly float OriginZ;
        private readonly float _floor2Y;

        private readonly bool[] _blocked;
        private readonly bool[] _walkable2F;
        private readonly bool[] _isEscalatorCell;
        private readonly int[] _dist;
        private readonly Vector2[] _flow;
        private readonly Vector2[] _flow2F;
        private readonly Queue<int> _queue = new Queue<int>(32768);

        public MallNavGrid(MallGenerator mall, float cellSize = 4.5f)
        {
            CellSize = cellSize;
            float span = mall.HalfExtent * 2f;
            Width = Mathf.CeilToInt(span / cellSize);
            Height = Mathf.CeilToInt(span / cellSize);
            OriginX = -mall.HalfExtent;
            OriginZ = -mall.HalfExtent;
            _floor2Y = mall.Floor2Y;

            int count = Width * Height;
            _blocked = new bool[count];
            _walkable2F = new bool[count];
            _isEscalatorCell = new bool[count];
            _dist = new int[count * 2];
            _flow = new Vector2[count];
            _flow2F = new Vector2[count];

            float f2SampleY = _floor2Y + 0.5f;

            for (int gz = 0; gz < Height; gz++)
            {
                for (int gx = 0; gx < Width; gx++)
                {
                    int idx = gz * Width + gx;
                    float wx = OriginX + (gx + 0.5f) * CellSize;
                    float wz = OriginZ + (gz + 0.5f) * CellSize;

                    bool isWall1F = false;
                    bool isWall2F = false;
                    for (int i = 0; i < mall.Walls.Count; i++)
                    {
                        var w = mall.Walls[i];
                        if (w.IsLowObstacle) continue;
                        if (!isWall1F && w.BlocksAtHeight(0.5f) && w.ContainsXZ(wx, wz, 0.35f))
                            isWall1F = true;
                        if (!isWall2F && !w.IsRailing && w.BlocksAtHeight(f2SampleY) && w.ContainsXZ(wx, wz, 0.35f))
                            isWall2F = true;
                    }
                    _blocked[idx] = isWall1F;

                    // Check Floor 2 deck & circular rotunda 2F ring balcony walkability + escalator links
                    bool onDeck2F = mall.IsWalkableOnFloor2(wx, wz);
                    bool onEscalator = false;
                    for (int r = 0; r < mall.Ramps.Count; r++)
                    {
                        var rp = mall.Ramps[r];
                        if (rp.AscendDir >= 0 || rp.IsStairLanding)
                        {
                            if (wx >= rp.MinX - CellSize * 0.65f && wx <= rp.MaxX + CellSize * 0.65f &&
                                wz >= rp.MinZ - CellSize * 0.65f && wz <= rp.MaxZ + CellSize * 0.65f)
                            {
                                onEscalator = true;
                                break;
                            }
                        }
                    }

                    _isEscalatorCell[idx] = onEscalator;
                    _walkable2F[idx] = (onDeck2F || onEscalator) && !isWall2F;
                }
            }
        }

        public bool IsWalkable2FAt(float wx, float wz)
        {
            int gx = WorldToGridX(wx);
            int gz = WorldToGridZ(wz);
            return _walkable2F[gz * Width + gx];
        }

        public void RebuildFlowField(Vector3 targetWorldPos)
        {
            int count = Width * Height;
            int total = count * 2;
            for (int i = 0; i < total; i++) _dist[i] = int.MaxValue;

            int tx = WorldToGridX(targetWorldPos.x);
            int tz = WorldToGridZ(targetWorldPos.z);
            int baseIdx = tz * Width + tx;
            bool targetOn2F = targetWorldPos.y >= (_floor2Y - 1.5f) && _walkable2F[baseIdx];
            int startIdx = targetOn2F ? (count + baseIdx) : baseIdx;

            _queue.Clear();
            _dist[startIdx] = 0;
            _queue.Enqueue(startIdx);

            // Also seed nearest walkable neighbor if player is right on a railing/wall edge
            if (!targetOn2F && _blocked[baseIdx])
            {
                TryEnqueueFloor1(tx + 1, tz, 1);
                TryEnqueueFloor1(tx - 1, tz, 1);
                TryEnqueueFloor1(tx, tz + 1, 1);
                TryEnqueueFloor1(tx, tz - 1, 1);
            }

            while (_queue.Count > 0)
            {
                int cur = _queue.Dequeue();
                bool is2F = cur >= count;
                int local = is2F ? (cur - count) : cur;
                int cx = local % Width;
                int cz = local / Width;
                int nextDist = _dist[cur] + 1;

                if (!is2F)
                {
                    TryEnqueueFloor1(cx + 1, cz, nextDist);
                    TryEnqueueFloor1(cx - 1, cz, nextDist);
                    TryEnqueueFloor1(cx, cz + 1, nextDist);
                    TryEnqueueFloor1(cx, cz - 1, nextDist);

                    if (_isEscalatorCell[local] && _walkable2F[local])
                    {
                        int upIdx = count + local;
                        if (_dist[upIdx] > nextDist)
                        {
                            _dist[upIdx] = nextDist;
                            _queue.Enqueue(upIdx);
                        }
                    }
                }
                else
                {
                    TryEnqueueFloor2(cx + 1, cz, nextDist, count);
                    TryEnqueueFloor2(cx - 1, cz, nextDist, count);
                    TryEnqueueFloor2(cx, cz + 1, nextDist, count);
                    TryEnqueueFloor2(cx, cz - 1, nextDist, count);

                    if (_isEscalatorCell[local] && !_blocked[local])
                    {
                        if (_dist[local] > nextDist)
                        {
                            _dist[local] = nextDist;
                            _queue.Enqueue(local);
                        }
                    }
                }
            }

            // Compute smooth flow vectors for Floor 1 and Floor 2
            for (int gz = 0; gz < Height; gz++)
            {
                for (int gx = 0; gx < Width; gx++)
                {
                    int idx = gz * Width + gx;

                    // Floor 1 flow
                    if (_blocked[idx])
                    {
                        _flow[idx] = Vector2.zero;
                    }
                    else
                    {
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

                    // Floor 2 flow
                    if (!_walkable2F[idx])
                    {
                        _flow2F[idx] = Vector2.zero;
                    }
                    else
                    {
                        int bestD = _dist[count + idx];
                        float vx = 0f, vz = 0f;
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                if (dx == 0 && dz == 0) continue;
                                int nx = gx + dx, nz = gz + dz;
                                if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) continue;
                                int nIdx = nz * Width + nx;
                                if (!_walkable2F[nIdx]) continue;
                                if (_dist[count + nIdx] < bestD)
                                {
                                    bestD = _dist[count + nIdx];
                                    vx = dx;
                                    vz = dz;
                                }
                            }
                        }
                        float len = Mathf.Sqrt(vx * vx + vz * vz);
                        _flow2F[idx] = len > 0.001f ? new Vector2(vx / len, vz / len) : Vector2.zero;
                    }
                }
            }
        }

        private void TryEnqueueFloor1(int gx, int gz, int d)
        {
            if (gx < 0 || gx >= Width || gz < 0 || gz >= Height) return;
            int idx = gz * Width + gx;
            if (_blocked[idx] || _dist[idx] <= d) return;
            _dist[idx] = d;
            _queue.Enqueue(idx);
        }

        private void TryEnqueueFloor2(int gx, int gz, int d, int layerOffset)
        {
            if (gx < 0 || gx >= Width || gz < 0 || gz >= Height) return;
            int idx = gz * Width + gx;
            if (!_walkable2F[idx] || _dist[layerOffset + idx] <= d) return;
            _dist[layerOffset + idx] = d;
            _queue.Enqueue(layerOffset + idx);
        }

        public Vector2 SampleFlow(float wx, float wz)
        {
            int gx = WorldToGridX(wx);
            int gz = WorldToGridZ(wz);
            return _flow[gz * Width + gx];
        }

        public Vector2 SampleFlow(float wx, float wz, float wy)
        {
            int gx = WorldToGridX(wx);
            int gz = WorldToGridZ(wz);
            int idx = gz * Width + gx;
            if (wy >= _floor2Y - 1.5f)
            {
                Vector2 f2 = _flow2F[idx];
                if (f2.sqrMagnitude > 0.001f) return f2;
            }
            return _flow[idx];
        }

        private int WorldToGridX(float wx) => Mathf.Clamp(Mathf.FloorToInt((wx - OriginX) / CellSize), 0, Width - 1);
        private int WorldToGridZ(float wz) => Mathf.Clamp(Mathf.FloorToInt((wz - OriginZ) / CellSize), 0, Height - 1);
    }
}
