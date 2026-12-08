using System.Runtime.CompilerServices;

// 테스트 전용 진입점과 에디터 도구(SoundLibrary 채우기)에만 내부 API를 연다.
[assembly: InternalsVisibleTo("DefenceGame.Tests.Audio.EditMode")]
[assembly: InternalsVisibleTo("DefenceGame.Audio.Editor")]
