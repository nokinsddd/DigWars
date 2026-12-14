using System;
using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;

namespace PvpRts.Tests.EditMode.Visibility
{
    [TestFixture]
    public sealed class FogOfWarTests
    {
        [Test]
        public void Constructor_InvalidPlayerCount_Throws()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new FogOfWar(grid, 0));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new FogOfWar(grid, FogOfWar.PlayerCapacity + 1));
        }

        [Test]
        public void NewFog_AllCellsUnexplored()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);

            Assert.AreEqual(FogState.Unexplored, fog.GetState(0, 0, 0));
            Assert.AreEqual(FogState.Unexplored, fog.GetState(3, 7, 7));
            Assert.AreEqual(0, fog.GetChunkVersion(0, 0, 0));
        }

        [Test]
        public void ApplyVisibility_MarksCellsAndBumpsChunkVersion()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            var mask = new bool[grid.CellCount];
            var marked = new List<int>();
            int cell = grid.IndexOf(2, 3);
            mask[cell] = true;
            marked.Add(cell);

            fog.ApplyVisibility(0, mask, marked);

            Assert.AreEqual(FogState.Visible, fog.GetState(0, 2, 3));
            Assert.AreEqual(1, fog.GetChunkVersion(0, 0, 0));
            Assert.IsFalse(mask[cell]);
            Assert.AreEqual(0, marked.Count);
        }

        [Test]
        public void ApplyVisibility_LostCellsBecomeExploredAndStayExplored()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            var mask = new bool[grid.CellCount];
            var marked = new List<int>();
            int cell = grid.IndexOf(2, 3);
            mask[cell] = true;
            marked.Add(cell);
            fog.ApplyVisibility(0, mask, marked);

            fog.ApplyVisibility(0, mask, marked);

            Assert.AreEqual(FogState.Explored, fog.GetState(0, 2, 3));
            Assert.IsTrue(fog.IsExplored(0, 2, 3));
            Assert.IsFalse(fog.IsVisible(0, 2, 3));
        }

        [Test]
        public void ApplyVisibility_RepeatedSameMask_DoesNotBumpVersion()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            var mask = new bool[grid.CellCount];
            var marked = new List<int>();
            int cell = grid.IndexOf(2, 3);

            mask[cell] = true;
            marked.Add(cell);
            fog.ApplyVisibility(0, mask, marked);
            int version = fog.GetChunkVersion(0, 0, 0);

            mask[cell] = true;
            marked.Add(cell);
            fog.ApplyVisibility(0, mask, marked);

            Assert.AreEqual(version, fog.GetChunkVersion(0, 0, 0));
        }

        [Test]
        public void RevealAll_MarksEveryCellExploredForOnlyThatPlayer()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            int version = fog.GetChunkVersion(0, 0, 0);

            int changed = fog.RevealAll(0);

            Assert.AreEqual(grid.CellCount, changed);
            Assert.AreEqual(FogState.Explored, fog.GetState(0, 0, 0));
            Assert.AreEqual(FogState.Explored, fog.GetState(0, 7, 7));
            Assert.AreEqual(FogState.Unexplored, fog.GetState(1, 0, 0));
            Assert.Greater(fog.GetChunkVersion(0, 0, 0), version);
            Assert.AreEqual(0, fog.RevealAll(0));
        }

        [Test]
        public void SetVisionDisabled_AllCellsVisibleUntilRestored()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            var mask = new bool[grid.CellCount];
            var marked = new List<int>();
            int cell = grid.IndexOf(2, 3);
            mask[cell] = true;
            marked.Add(cell);
            fog.ApplyVisibility(0, mask, marked);
            int version = fog.GetChunkVersion(0, 0, 0);

            Assert.IsTrue(fog.SetVisionDisabled(0, true));
            Assert.IsTrue(fog.IsVisionDisabled(0));
            Assert.AreEqual(FogState.Visible, fog.GetState(0, 0, 0));
            Assert.AreEqual(FogState.Visible, fog.GetState(0, 7, 7));
            Assert.AreEqual(FogState.Visible, fog.GetStateAt(0, cell));
            Assert.IsTrue(fog.IsVisible(0, 7, 7));
            Assert.IsTrue(fog.IsExplored(0, 7, 7));
            Assert.Greater(fog.GetChunkVersion(0, 0, 0), version);
            Assert.AreEqual(FogState.Unexplored, fog.GetState(1, 0, 0));

            Assert.IsTrue(fog.SetVisionDisabled(0, false));
            Assert.IsFalse(fog.IsVisionDisabled(0));
            Assert.AreEqual(FogState.Visible, fog.GetState(0, 2, 3));
            Assert.AreEqual(FogState.Unexplored, fog.GetState(0, 7, 7));
        }

        [Test]
        public void SetVisionDisabled_SameState_DoesNotBumpChunkVersion()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            Assert.IsFalse(fog.SetVisionDisabled(0, false));

            Assert.IsTrue(fog.SetVisionDisabled(0, true));
            int version = fog.GetChunkVersion(0, 0, 0);
            Assert.IsFalse(fog.SetVisionDisabled(0, true));
            Assert.AreEqual(version, fog.GetChunkVersion(0, 0, 0));
        }

        [Test]
        public void ApplyVisibility_IsPerPlayer()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);
            var mask = new bool[grid.CellCount];
            var marked = new List<int>();
            int cell = grid.IndexOf(2, 3);
            mask[cell] = true;
            marked.Add(cell);

            fog.ApplyVisibility(0, mask, marked);

            Assert.AreEqual(FogState.Visible, fog.GetState(0, 2, 3));
            Assert.AreEqual(FogState.Unexplored, fog.GetState(1, 2, 3));
        }
    }
}
