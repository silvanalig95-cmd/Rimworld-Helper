using System;
using System.Collections.Generic;

namespace ColonyCouncil
{
    /// <summary>
    /// The pure rules for moving a group of things together (Building/GroupMove.cs), with no game types, so the tests run
    /// them the way the game does. Cells are (x, z) with z to the north; a facing is 0 north, 1 east, 2 south, 3 west, as
    /// Rot4.
    ///
    /// A thing stands on its centre cell (its Position) and covers a rect by the game's own rule (GenAdj.OccupiedRect and
    /// AdjustForRotation): its size, with the sides swapped when it faces east or west, and moved back one cell along an
    /// even side when it faces south, east or west. So a 2x1 table turned south from where it stood facing north covers
    /// the cell to the west of its centre instead of the one to the east.
    ///
    /// The group turns as a whole by quarter turns clockwise about its middle: the middle cell of the cells it covers,
    /// which stays under the mouse. Each piece's rect turns with the group; a piece that turns (rotatable) turns its facing
    /// as many quarters and keeps its place against the others; a piece that can't turn keeps its facing and its own
    /// footprint, set on the middle of where its turned rect lies. The turns are always counted from the layout as it
    /// stood, so turning back and forth never drifts.
    /// </summary>
    public static class GroupMoveMath
    {
        /// <summary>A rect of cells: its south-west cell and its width (along x) and height (along z).</summary>
        public struct Box : IEquatable<Box>
        {
            public int x, z, w, h;

            public Box(int x, int z, int w, int h)
            {
                this.x = x;
                this.z = z;
                this.w = w;
                this.h = h;
            }

            public int MaxX => x + w - 1;
            public int MaxZ => z + h - 1;
            public bool Contains(int cx, int cz) => cx >= x && cx <= MaxX && cz >= z && cz <= MaxZ;
            public bool Overlaps(Box o) => x <= o.MaxX && o.x <= MaxX && z <= o.MaxZ && o.z <= MaxZ;
            public Box Shift(int dx, int dz) => new Box(x + dx, z + dz, w, h);
            public bool Equals(Box o) => x == o.x && z == o.z && w == o.w && h == o.h;
            public override bool Equals(object obj) => obj is Box b && Equals(b);
            public override int GetHashCode() => ((x * 397 + z) * 397 + w) * 397 + h;
            public override string ToString() => $"({x},{z}) {w}x{h}";
        }

        /// <summary>
        /// One piece of the group as it stands: its centre cell, its def's size (x by z, as defined, facing north), its
        /// facing, and whether it can turn (the def's rotatable).
        /// </summary>
        public struct Piece
        {
            public int x, z, sizeX, sizeZ, rot;
            public bool rotatable;

            public Piece(int x, int z, int sizeX, int sizeZ, int rot, bool rotatable = true)
            {
                this.x = x;
                this.z = z;
                this.sizeX = sizeX;
                this.sizeZ = sizeZ;
                this.rot = rot;
                this.rotatable = rotatable;
            }

            public Box Covers => Occupied(x, z, rot, sizeX, sizeZ);
        }

        /// <summary>Where a piece goes: its centre cell, its facing and the rect it covers there.</summary>
        public struct Spot
        {
            public int x, z, rot;
            public Box covers;
        }

        /// <summary>A facing kept to 0..3.</summary>
        public static int Norm(int rot) => ((rot % 4) + 4) % 4;

        /// <summary>a / b rounded down, also for a negative a.</summary>
        public static int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);

        /// <summary>The cells a thing of this size covers at this centre and facing: the game's GenAdj.OccupiedRect, rule for rule.</summary>
        public static Box Occupied(int cx, int cz, int rot, int sizeX, int sizeZ)
        {
            rot = Norm(rot);
            int sx = sizeX, sz = sizeZ;
            if (!(sx == 1 && sz == 1))
            {
                if (rot == 1 || rot == 3)
                {
                    int t = sx;
                    sx = sz;
                    sz = t;
                }
                switch (rot)
                {
                    case 1:
                        if (sz % 2 == 0) cz--;
                        break;
                    case 2:
                        if (sx % 2 == 0) cx--;
                        if (sz % 2 == 0) cz--;
                        break;
                    case 3:
                        if (sx % 2 == 0) cx--;
                        break;
                }
            }
            return new Box(cx - (sx - 1) / 2, cz - (sz - 1) / 2, sx, sz);
        }

        /// <summary>
        /// The centre cell that puts a thing of this size and facing on exactly this rect (the reverse of
        /// <see cref="Occupied"/>); the rect must have the thing's turned sides.
        /// </summary>
        public static void CentreFor(Box b, int rot, int sizeX, int sizeZ, out int cx, out int cz)
        {
            rot = Norm(rot);
            cx = b.x + (b.w - 1) / 2;
            cz = b.z + (b.h - 1) / 2;
            if (sizeX == 1 && sizeZ == 1) return;
            switch (rot)
            {
                case 1:
                    if (b.h % 2 == 0) cz++;
                    break;
                case 2:
                    if (b.w % 2 == 0) cx++;
                    if (b.h % 2 == 0) cz++;
                    break;
                case 3:
                    if (b.w % 2 == 0) cx++;
                    break;
            }
        }

        /// <summary>A cell's offset turned by <paramref name="quarters"/> quarter turns clockwise (north to east) about (0, 0).</summary>
        public static void TurnPoint(int dx, int dz, int quarters, out int rx, out int rz)
        {
            rx = dx;
            rz = dz;
            for (int i = Norm(quarters); i > 0; i--)
            {
                int t = rx;
                rx = rz;
                rz = -t;
            }
        }

        /// <summary>A rect turned by quarter turns clockwise about the cell (0, 0).</summary>
        public static Box TurnBox(Box b, int quarters)
        {
            TurnPoint(b.x, b.z, quarters, out int ax, out int az);
            TurnPoint(b.MaxX, b.MaxZ, quarters, out int bx, out int bz);
            return new Box(Math.Min(ax, bx), Math.Min(az, bz), Math.Abs(ax - bx) + 1, Math.Abs(az - bz) + 1);
        }

        /// <summary>The rect around all of these.</summary>
        public static Box Around(IList<Box> boxes)
        {
            if (boxes == null || boxes.Count == 0) return new Box(0, 0, 0, 0);
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            foreach (var b in boxes)
            {
                minX = Math.Min(minX, b.x);
                minZ = Math.Min(minZ, b.z);
                maxX = Math.Max(maxX, b.MaxX);
                maxZ = Math.Max(maxZ, b.MaxZ);
            }
            return new Box(minX, minZ, maxX - minX + 1, maxZ - minZ + 1);
        }

        /// <summary>
        /// The group's middle: the middle cell of the cells it covers (the west or south one of the two middle cells along
        /// an even side). The group turns about it and it stays under the mouse.
        /// </summary>
        public static void Middle(IList<Box> boxes, out int mx, out int mz)
        {
            var a = Around(boxes);
            mx = a.x + (a.w - 1) / 2;
            mz = a.z + (a.h - 1) / 2;
        }

        /// <summary>
        /// Where a piece goes when the group's middle (<paramref name="midX"/>, <paramref name="midZ"/>) is put down on the
        /// cell (<paramref name="atX"/>, <paramref name="atZ"/>) turned by <paramref name="quarters"/> quarter turns clockwise.
        /// </summary>
        public static Spot Place(Piece p, int midX, int midZ, int atX, int atZ, int quarters)
        {
            quarters = Norm(quarters);
            var stands = p.Covers;
            var turned = TurnBox(stands.Shift(-midX, -midZ), quarters);
            int rot = p.rotatable ? Norm(p.rot + quarters) : Norm(p.rot);
            Box target;
            if (p.rotatable || (turned.w == stands.w && turned.h == stands.h)) target = turned;
            else
            {
                // It can't turn: its own footprint, on the middle of where it would lie turned (twice the cell numbers, so a
                // middle between two cells stays exact until it's rounded down once).
                int mx2 = 2 * turned.x + turned.w - 1, mz2 = 2 * turned.z + turned.h - 1;
                target = new Box(FloorDiv(mx2 - (stands.w - 1), 2), FloorDiv(mz2 - (stands.h - 1), 2), stands.w, stands.h);
            }
            target = target.Shift(atX, atZ);
            CentreFor(target, rot, p.sizeX, p.sizeZ, out int cx, out int cz);
            return new Spot { x = cx, z = cz, rot = rot, covers = target };
        }

        /// <summary>Whether a cell is one of the group's own: covered by one of its pieces where they stand now.</summary>
        public static bool OwnCell(IList<Box> own, int x, int z)
        {
            if (own == null) return false;
            for (int i = 0; i < own.Count; i++)
                if (own[i].Contains(x, z)) return true;
            return false;
        }

        /// <summary>Whether a piece's new place is the one it stands on now (nothing to order for it).</summary>
        public static bool Unmoved(Piece p, Spot s) => p.x == s.x && p.z == s.z && Norm(p.rot) == Norm(s.rot);

        // ---------------- The moves under way (Building/GroupMove.cs, GroupMoves) ----------------

        /// <summary>Its reinstall order is placed: watched until it stands at its new place, so it is never taken apart on the way.</summary>
        public const int StageOrdered = 0;

        /// <summary>A wall waiting for what hangs on it to be taken down before its own reinstall order is placed.</summary>
        public const int StageWallWaits = 1;

        /// <summary>A hung thing with the game's uninstall order on it, to come off its wall before the wall goes.</summary>
        public const int StageTakeDown = 2;

        /// <summary>A hung thing taken down and packed, waiting for its wall to stand at its new place to be hung again.</summary>
        public const int StageHangBack = 3;

        /// <summary>Days a move under way is watched before it is let go (the orders stay; only the watching ends).</summary>
        public const int MaxDays = 15;

        /// <summary>
        /// What a stage turns into when the thing in it is looked at again: <paramref name="spawned"/> whether it stands on the
        /// map, <paramref name="arrived"/> whether it stands at its new place, <paramref name="hasOrder"/> whether its order
        /// is still there; -1 when the entry is let go. A wall waiting (<see cref="StageWallWaits"/>) and a thing waiting to be
        /// hung again (<see cref="StageHangBack"/>) are decided by the game side and stay as they are here.
        /// </summary>
        public static int NextStage(int stage, bool spawned, bool arrived, bool hasOrder)
        {
            switch (stage)
            {
                case StageOrdered:
                    return arrived || !hasOrder ? -1 : StageOrdered;
                case StageTakeDown:
                    if (!spawned) return StageHangBack;
                    return hasOrder ? StageTakeDown : -1;
                case StageWallWaits:
                case StageHangBack:
                    return stage;
                default:
                    return -1;
            }
        }

        /// <summary>A builder's job to take apart what is in the way of an order stays as the game made it.</summary>
        public const int BlockerAsIs = 0;

        /// <summary>The thing in the way is uninstalled instead (the game's uninstall job): packed, to be carried to its own new place.</summary>
        public const int BlockerUninstall = 1;

        /// <summary>No job yet: a wall something moving with it still hangs on, taken up only once that is down.</summary>
        public const int BlockerWait = 2;

        /// <summary>
        /// What becomes of a builder's job for a thing in the way of an order (Building/GroupMovePatches.cs):
        /// <paramref name="takeApart"/> whether the game's job would take it apart (deconstruct), <paramref name="keepWhole"/>
        /// whether it must be kept whole (one of a group under way, or anything with a reinstall order of its own), and
        /// <paramref name="stillHung"/> whether something moving with it still hangs on it. A thing kept whole is never
        /// taken apart.
        /// </summary>
        public static int BlockerJob(bool takeApart, bool keepWhole, bool stillHung)
        {
            if (!takeApart || !keepWhole) return BlockerAsIs;
            return stillHung ? BlockerWait : BlockerUninstall;
        }

        // ---------------- The mouse wheel ----------------

        /// <summary>
        /// The least time between two turns by the wheel, in real seconds: a wheel or a touchpad sends many small scrolls, and
        /// without it the group would spin.
        /// </summary>
        public const float WheelGapSeconds = 0.15f;

        /// <summary>
        /// A turn from the wheel: +1 clockwise when it scrolls down (towards the player), -1 when it scrolls up, 0 for none or
        /// within <see cref="WheelGapSeconds"/> of the last turn. The scroll is used up either way, so the camera never zooms
        /// while a group is held.
        /// </summary>
        public static int WheelTurn(float deltaY, float now, float lastTurnAt)
        {
            if (deltaY == 0f || now - lastTurnAt < WheelGapSeconds) return 0;
            return deltaY > 0f ? 1 : -1;
        }

        /// <summary>A turn of the group in degrees, 0, 90, 180 or 270, clockwise.</summary>
        public static int Degrees(int quarters) => Norm(quarters) * 90;

        // ---------------- The words ----------------

        /// <summary>The message key after a click: <c>CC_GroupMove_Done</c> when everything ordered fits, <c>CC_GroupMove_DoneSome</c> when some stay.</summary>
        public static string DoneKey(int stay) => stay > 0 ? "CC_GroupMove_DoneSome" : "CC_GroupMove_Done";

        /// <summary>How many things, one or many: <c>CC_GroupMove_Count_One</c> or <c>CC_GroupMove_Count_Many</c>.</summary>
        public static string CountKey(int n) => n == 1 ? "CC_GroupMove_Count_One" : "CC_GroupMove_Count_Many";

        /// <summary>How many stay where they are: <c>CC_GroupMove_Stay_One</c> or <c>CC_GroupMove_Stay_Many</c>.</summary>
        public static string StayKey(int n) => n == 1 ? "CC_GroupMove_Stay_One" : "CC_GroupMove_Stay_Many";

        /// <summary>
        /// The game's own reason as part of a sentence: trimmed, without its full stop, its first letter small unless the
        /// word is a name or an abbreviation (its second letter is a capital too).
        /// </summary>
        public static string Clause(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "";
            string s = reason.Trim();
            while (s.Length > 0 && (s[s.Length - 1] == '.' || s[s.Length - 1] == ' ')) s = s.Substring(0, s.Length - 1);
            if (s.Length >= 2 && char.IsUpper(s[0]) && !char.IsUpper(s[1])) s = char.ToLowerInvariant(s[0]) + s.Substring(1);
            else if (s.Length == 1) s = s.ToLowerInvariant();
            return s;
        }

        /// <summary>
        /// The reason most of the pieces that stay share (the first given among equals), how many share it, and how many
        /// other reasons there are.
        /// </summary>
        public static string Commonest(IList<string> reasons, out int count, out int others)
        {
            count = 0;
            others = 0;
            if (reasons == null || reasons.Count == 0) return "";
            var seen = new List<string>();
            var counts = new List<int>();
            foreach (var r in reasons)
            {
                string k = r ?? "";
                int i = seen.IndexOf(k);
                if (i < 0)
                {
                    seen.Add(k);
                    counts.Add(1);
                }
                else counts[i]++;
            }
            int best = 0;
            for (int i = 1; i < seen.Count; i++)
                if (counts[i] > counts[best]) best = i;
            count = counts[best];
            others = seen.Count - 1;
            return seen[best];
        }

        /// <summary>The reasons the note by the mouse lists, most shared first, at most <paramref name="max"/>.</summary>
        public static List<(string reason, int count)> Grouped(IList<string> reasons, int max)
        {
            var seen = new List<string>();
            var counts = new List<int>();
            if (reasons != null)
                foreach (var r in reasons)
                {
                    string k = r ?? "";
                    int i = seen.IndexOf(k);
                    if (i < 0)
                    {
                        seen.Add(k);
                        counts.Add(1);
                    }
                    else counts[i]++;
                }
            var order = new List<int>();
            for (int i = 0; i < seen.Count; i++) order.Add(i);
            // Most shared first; among equals, as first given (a stable sort).
            order.Sort((a, b) => counts[b] != counts[a] ? counts[b].CompareTo(counts[a]) : a.CompareTo(b));
            var list = new List<(string, int)>();
            for (int i = 0; i < order.Count && i < max; i++) list.Add((seen[order[i]], counts[order[i]]));
            return list;
        }
    }
}
