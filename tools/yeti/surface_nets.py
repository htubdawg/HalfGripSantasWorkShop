"""Surface extraction from HalfGripOpenWorld/tools/deer/meshtools.py at
008ce305da0c8991e85a5bee0bd0cc6b51bfc48e, originally Claudeinoid/sculpt/sculpt.py.
"""

import numpy as np


def surface_nets(sdf, lo, hi, h):
    xs, ys, zs = [np.arange(lo[i], hi[i] + h, h) for i in range(3)]
    F = np.empty((len(xs), len(ys), len(zs)))
    X, Z = np.meshgrid(xs, zs, indexing='ij')
    for j, y in enumerate(ys):
        P = np.c_[X.ravel(), np.full(X.size, y), Z.ravel()]
        F[:, j, :] = sdf(P).reshape(X.shape)
    inside = F < 0
    nx, ny, nz = F.shape
    corners = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    cnt = np.zeros((nx - 1, ny - 1, nz - 1), np.int8)
    for (i, j, k) in corners:
        cnt += inside[i:nx - 1 + i, j:ny - 1 + j, k:nz - 1 + k]
    active = (cnt > 0) & (cnt < 8)
    ai = np.argwhere(active)
    vid = -np.ones(active.shape, np.int64); vid[active] = np.arange(len(ai))
    acc = np.zeros((len(ai), 3)); n = np.zeros(len(ai))
    I, J, K = ai.T
    for a in range(8):
        for b in range(a + 1, 8):
            ca, cb = np.array(corners[a]), np.array(corners[b])
            if np.abs(ca - cb).sum() != 1: continue
            fa = F[I + ca[0], J + ca[1], K + ca[2]]; fb = F[I + cb[0], J + cb[1], K + cb[2]]
            m = (fa < 0) != (fb < 0)
            t = fa[m] / (fa[m] - fb[m])
            acc[m] += ca + t[:, None] * (cb - ca); n[m] += 1
    V = np.array(lo) + (ai + acc / n[:, None]) * h
    tris = []
    for ax in range(3):
        o1, o2 = [a for a in range(3) if a != ax]
        s0 = [slice(None)] * 3; s1 = [slice(None)] * 3
        s0[ax] = slice(0, -1); s1[ax] = slice(1, None)
        a_in = inside[tuple(s0)]; ch = a_in != inside[tuple(s1)]
        pts = np.argwhere(ch)
        ok = (pts[:, o1] >= 1) & (pts[:, o1] <= F.shape[o1] - 2) & (pts[:, o2] >= 1) & (pts[:, o2] <= F.shape[o2] - 2)
        pts = pts[ok]; inn = a_in[tuple(pts.T)]
        def cell(d1, d2):
            q = pts.copy(); q[:, o1] -= d1; q[:, o2] -= d2; return vid[tuple(q.T)]
        q0, q1, q2, q3 = cell(1, 1), cell(0, 1), cell(0, 0), cell(1, 0)
        t1 = np.c_[q0, q1, q2]; t2 = np.c_[q0, q2, q3]
        for t in (t1, t2):
            nrm = np.cross(V[t[:, 1]] - V[t[:, 0]], V[t[:, 2]] - V[t[:, 0]])
            want = np.where(inn, 1.0, -1.0)
            flip = nrm[:, ax] * want < 0
            t[flip] = t[flip][:, ::-1]
            tris.append(t)
    return V, np.vstack(tris)
