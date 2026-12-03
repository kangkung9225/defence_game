using System.Runtime.CompilerServices;

// SoundLibrary.SetEntriesForTests 같은 테스트 전용 진입점을 EditMode 테스트에만 연다.
[assembly: InternalsVisibleTo("DefenceGame.Tests.Audio.EditMode")]
