using FFMediaToolkit.Decoding;
using NLog;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VkNet.Model.Attachments;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace MusicX.Services.Player.Sources;

public class VkMediaSource : MediaSourceBase
{
    private readonly Logger _logger;

    public VkMediaSource(Logger logger)
    {
        _logger = logger;
    }

    public override async Task<bool> OpenWithMediaPlayerAsync(MediaPlayer player, Audio track,
        CancellationToken cancellationToken = default, AudioEqualizer equalizer = null)
    {
        if (string.IsNullOrEmpty(track.Url?.ToString()))
            return false;

        try
        {
            // Avalonia-порт: обычный MediaSource вместо FFmpegInteropX
            var mediaSource = await CreateWinRtMediaSource(track, cancellationToken: cancellationToken);
            var playbackItem = new MediaPlaybackItem(mediaSource);

            MediaItemDisplayProperties props = playbackItem.GetDisplayProperties();
            props.Type = Windows.Media.MediaPlaybackType.Music;
            props.MusicProperties.Title = track.Title;
            props.MusicProperties.AlbumArtist = track.Artist;

            if (track.Album?.Thumb != null)
            {
                var imageStreamRef = RandomAccessStreamReference.CreateFromUri(new Uri(
                    track.Album.Thumb.Photo600 ??
                    track.Album.Thumb.Photo270 ??
                    track.Album.Thumb.Photo300
                ));
                props.Thumbnail = imageStreamRef;
            }
            else
            {
                props.Thumbnail = null;
            }

            playbackItem.ApplyDisplayProperties(props);
            player.Source = playbackItem;
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            _logger.Error(e, "Failed to use MediaSource for vk media source");

            try
            {
                var baseMediaOptions = GetMediaOptions();
                var mediaOptions = new MediaOptions
                {
                    StreamsToLoad = baseMediaOptions.StreamsToLoad,
                    AudioSampleFormat = baseMediaOptions.AudioSampleFormat,
                };

                mediaOptions.DemuxerOptions.FlagDiscardCorrupt = baseMediaOptions.DemuxerOptions.FlagDiscardCorrupt;
                mediaOptions.DemuxerOptions.FlagEnableFastSeek = baseMediaOptions.DemuxerOptions.FlagEnableFastSeek;
                mediaOptions.DemuxerOptions.SeekToAny = baseMediaOptions.DemuxerOptions.SeekToAny;
                mediaOptions.DemuxerOptions.PrivateOptions = new Dictionary<string, string>(baseMediaOptions.DemuxerOptions.PrivateOptions);

                if (equalizer != null)
                {
                    string filterString = equalizer.GetFFmpegFilterString();
                    if (!string.IsNullOrEmpty(filterString))
                        mediaOptions.EqualizerArgs = filterString;
                }

                var playbackItem = await Task.Run(() =>
                {
                    using var file = MediaFile.Open(track.Url.ToString(), mediaOptions);
                    return CreateMediaPlaybackItem(file);
                }, cancellationToken);

                MediaItemDisplayProperties props = playbackItem.GetDisplayProperties();
                props.Type = Windows.Media.MediaPlaybackType.Music;
                props.MusicProperties.Title = track.Title;
                props.MusicProperties.AlbumArtist = track.Artist;

                if (track.Album?.Thumb != null)
                {
                    var imageStreamRef = RandomAccessStreamReference.CreateFromUri(new Uri(
                        track.Album.Thumb.Photo600 ??
                        track.Album.Thumb.Photo270 ??
                        track.Album.Thumb.Photo300
                    ));
                    props.Thumbnail = imageStreamRef;
                }
                else
                {
                    props.Thumbnail = null;
                }

                playbackItem.ApplyDisplayProperties(props);
                player.Source = playbackItem;
            }
            catch (Exception fallbackEx)
            {
                _logger.Error(fallbackEx, "Fallback FFmpeg decoder also failed for vk media source");
                return false;
            }
        }

        return true;
    }
}
