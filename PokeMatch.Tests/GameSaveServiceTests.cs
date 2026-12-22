using System;
using System.IO;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using Xunit;

namespace PokeMatch.Tests
{
    public sealed class GameSaveServiceTests : IDisposable
    {
        private readonly string _tempDirectory;
        private readonly string _savePath;
        private readonly GameSaveService _service;

        public GameSaveServiceTests()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), $"PokeMatchSaveTests_{Guid.NewGuid():N}");
            _savePath = Path.Combine(_tempDirectory, "savegame.json");
            _service = new GameSaveService(_savePath);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
        }

        [Fact]
        public void HasValidSave_WhenFileMissing_ReturnsFalse()
        {
            Assert.False(_service.HasValidSave());
            Assert.Null(_service.Load());
            Assert.False(_service.TryLoad(out var data, out var board));
            Assert.Null(data);
            Assert.Null(board);
        }

        [Fact]
        public void SaveAndLoad_RoundTripsBoardAndHudState()
        {
            var original = BoardModel.FromLayout(
                "12.2",
                "1...",
                ".33.");
            original[0, 0].Select();

            bool saved = _service.Save(original, score: 450, remainingSeconds: 87, lives: 2, difficulty: "MEDIUM");

            Assert.True(saved);
            Assert.True(_service.HasValidSave());
            Assert.True(_service.TryLoad(out var loaded, out var restoredBoard));
            Assert.NotNull(loaded);
            Assert.NotNull(restoredBoard);

            Assert.Equal("MEDIUM", loaded!.Difficulty);
            Assert.Equal(450, loaded.Score);
            Assert.Equal(87, loaded.RemainingSeconds);
            Assert.Equal(2, loaded.Lives);
            Assert.Equal(original.ToMatrix(), restoredBoard!.ToMatrix());
            Assert.Equal(TileState.Normal, restoredBoard[0, 0].State);
            Assert.True(restoredBoard[0, 2].IsDeleted);
        }

        [Fact]
        public void Save_OverwritesExistingFileWithoutLeavingTempFiles()
        {
            var firstBoard = BoardModel.FromLayout("11", "22");
            var secondBoard = BoardModel.FromLayout("..", "33");

            Assert.True(_service.Save(firstBoard, score: 100, remainingSeconds: 90, lives: 3));
            Assert.True(_service.Save(secondBoard, score: 250, remainingSeconds: 70, lives: 2, difficulty: "HARD"));

            var tmpFiles = Directory.GetFiles(_tempDirectory, "*.tmp");
            Assert.Empty(tmpFiles);

            Assert.True(_service.TryLoad(out var loaded, out var restored));
            Assert.Equal(250, loaded!.Score);
            Assert.Equal("HARD", loaded.Difficulty);
            Assert.Equal(secondBoard.ToMatrix(), restored!.ToMatrix());
        }

        [Fact]
        public void DeleteSave_RemovesExistingFile()
        {
            var board = BoardModel.FromLayout("11", "22");
            Assert.True(_service.Save(board, score: 50, remainingSeconds: 60, lives: 3));
            Assert.True(_service.HasValidSave());

            _service.DeleteSave();

            Assert.False(File.Exists(_savePath));
            Assert.False(_service.HasValidSave());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   \r\n\t  ")]
        [InlineData("{ not valid json")]
        [InlineData("null")]
        [InlineData("{\"Version\":99,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[1,1],[2,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":-1,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[1,1],[2,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":0,\"Lives\":3,\"BoardMatrix\":[[1,1],[2,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":0,\"BoardMatrix\":[[1,1],[2,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[1,1],[2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[1,-1],[2,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[1,1],[1,2]]}")]
        [InlineData("{\"Version\":1,\"Rows\":2,\"Columns\":2,\"Score\":10,\"RemainingSeconds\":30,\"Lives\":3,\"BoardMatrix\":[[0,0],[0,0]]}")]
        public void Load_WhenFileEmptyOrCorrupted_ReturnsNullWithoutCrashing(string fileContent)
        {
            Directory.CreateDirectory(_tempDirectory);
            File.WriteAllText(_savePath, fileContent);

            Assert.False(_service.HasValidSave());
            Assert.Null(_service.Load());
            Assert.False(_service.TryLoad(out var data, out var board));
            Assert.Null(data);
            Assert.Null(board);
        }

        [Fact]
        public void Save_WithInvalidData_ThrowsArgumentExceptionAndDoesNotCreateFile()
        {
            var invalid = new GameSaveData
            {
                Rows = 2,
                Columns = 2,
                Score = 10,
                RemainingSeconds = 30,
                Lives = 3,
                BoardMatrix = new[]
                {
                    new[] { 1, 2 },
                    new[] { 1, 3 } // odd count for id 2 and 3
                }
            };

            Assert.Throws<ArgumentException>(() => _service.Save(invalid));
            Assert.False(File.Exists(_savePath));
        }
    }
}

