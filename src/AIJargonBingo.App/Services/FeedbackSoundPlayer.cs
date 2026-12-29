using System.Diagnostics;
using System.Runtime.InteropServices;
using AIJargonBingo.Core;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace AIJargonBingo_App.Services;

public sealed class FeedbackSoundPlayer
{
    private MediaPlayer? _player;

    public void Play(GameplayFeedback? feedback, bool enabled)
    {
        if (!GameplayFeedbackMapping.ShouldPlay(feedback, enabled)) return;

        try
        {
            if (_player is null)
            {
                _player = new MediaPlayer { AutoPlay = false, Volume = 0.3 };
                _player.MediaFailed += (_, args) => Debug.WriteLine($"Feedback audio failed: {args.ErrorMessage}");
            }

            var file = feedback switch
            {
                GameplayFeedback.Correct => "correct.wav",
                GameplayFeedback.Incorrect => "incorrect.wav",
                GameplayFeedback.Complete => "complete.wav",
                _ => throw new InvalidOperationException("Unsupported feedback sound.")
            };
            _player.Source = MediaSource.CreateFromUri(new Uri($"ms-appx:///Assets/Sounds/{file}"));
            _player.Play();
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
            Debug.WriteLine($"Feedback audio unavailable: {exception.Message}");
        }
    }
}
