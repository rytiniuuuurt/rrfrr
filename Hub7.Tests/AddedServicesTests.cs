using System.Threading;
using Hub7.Core.Services;
using Xunit;

namespace Hub7.Tests
{
    public sealed class AddedServicesTests
    {
        [Fact]
        public void HotkeyParser_accepts_valid_gesture()
        {
            HotkeyParser parser = new HotkeyParser();
            uint modifiers;
            uint key;

            Assert.True(parser.TryParse("Ctrl+Alt+1", out modifiers, out key));
            Assert.Equal((uint)(HotkeyParser.ModControl | HotkeyParser.ModAlt), modifiers);
            Assert.Equal((uint)'1', key);
        }

        [Fact]
        public void HotkeyParser_rejects_broken_gesture()
        {
            HotkeyParser parser = new HotkeyParser();
            uint modifiers;
            uint key;

            Assert.False(parser.TryParse("Ctrl+Whatever", out modifiers, out key));
        }

        [Fact]
        public void MusicLibrary_supports_declared_formats()
        {
            Assert.True(MusicLibraryService.IsSupported("track.mp3"));
            Assert.True(MusicLibraryService.IsSupported("track.wav"));
            Assert.True(MusicLibraryService.IsSupported("track.m4a"));
            Assert.False(MusicLibraryService.IsSupported("track.flac"));
        }

        [Fact]
        public void SearchService_returns_empty_for_empty_query()
        {
            SearchService service = new SearchService(new ISearchProvider[0]);
            var results = service.SearchAsync(string.Empty, CancellationToken.None).GetAwaiter().GetResult();

            Assert.Empty(results);
        }
    }
}
