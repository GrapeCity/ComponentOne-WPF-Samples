using C1.DataCollection;
using FlexGridExplorer.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace FlexGridExplorer
{
    public class YouTubeDataCollection : C1CursorDataCollection<YouTubeVideo>
    {
        private string _q;
        private string _orderBy = "relevance";
        private SemaphoreSlim _searchSemaphore = new SemaphoreSlim(1);

        public YouTubeDataCollection()
        {
            PageSize = 20;
        }

        public int PageSize { get; set; }

        public override bool HasMoreItems
        {
            get { return _q != null && base.HasMoreItems; }
        }

        public async Task SearchAsync(string q)
        {
            //Sets the filter string and wait the Delay time.
            _q = q;
            await Task.Delay(500);
            if (_q != q)//If the text changed means there was another keystroke.
                return;
            try
            {
                await _searchSemaphore.WaitAsync();

                if (_q != q)//If the text changed means there was another keystroke.
                    return;

                await RefreshAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
            finally
            {
                _searchSemaphore.Release();
            }
        }

        public async Task OrderAsync(string orderBy)
        {
            _orderBy = orderBy;
            if (_q != null)
                await RefreshAsync();
        }

        protected override async Task<Tuple<string, IReadOnlyList<YouTubeVideo>>> GetPageAsync(int startingIndex, string pageToken, int? count = null, IReadOnlyList<SortDescription> sortDescriptions = null, FilterExpression filterExpresssion = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            return await LoadVideosAsync(_q, _orderBy, pageToken, PageSize, cancellationToken);
        }

        public static async Task<Tuple<string, IReadOnlyList<YouTubeVideo>>> LoadVideosAsync(string q, string orderBy, string pageToken, int maxResults, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (q == null) q = "";

            var youtubeUrl = string.Format("https://www.googleapis.com/youtube/v3/search?part=snippet&type=video&q={0}&order={1}&maxResults={2}{3}&key={4}", Uri.EscapeUriString(q), orderBy, maxResults, string.IsNullOrWhiteSpace(pageToken) ? "" : "&pageToken=" + pageToken, "AIzaSyCGIvlreIsHaOVVoR2JAPJnbHkSUv3v4y0");

            var client = new HttpClient();
            var response = await client.GetAsync(youtubeUrl, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var videos = new List<YouTubeVideo>();
                var text = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize(text, YouTubeSearchResultContext.Default.YouTubeSearchResult);
                foreach (var item in result.Items)
                {
                    var video = new YouTubeVideo()
                    {
                        Title = item.Snippet.Title,
                        Description = item.Snippet.Description,
                        Thumbnail = item.Snippet.Thumbnails.Default.Url,
                        Link = "http://www.youtube.com/watch?v=" + item.Id.VideoId,
                        ChannelTitle = item.Snippet.ChannelTitle,
                    };
                    videos.Add(video);
                }
                return new Tuple<string, IReadOnlyList<YouTubeVideo>>(result.NextPageToken, videos);
            }
            else
            {
                throw new Exception(await response.Content.ReadAsStringAsync());
            }

        }
    }

    [JsonSerializable(typeof(YouTubeSearchResult))]
    [JsonSerializable(typeof(YouTubeSearchItemResult))]
    [JsonSerializable(typeof(YouTubeVideoId))]
    [JsonSerializable(typeof(YouTubeSnippet))]
    [JsonSerializable(typeof(YouTubeThumbnails))]
    [JsonSerializable(typeof(YouTubeThumbnail))]
    [JsonSerializable(typeof(YouTubeVideo))]
    public partial class YouTubeSearchResultContext : JsonSerializerContext
    {
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeSearchResult
    {
        [JsonPropertyName("nextPageToken")]
        public string NextPageToken { get; set; }
        [JsonPropertyName("items")]
        public YouTubeSearchItemResult[] Items { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeSearchItemResult
    {
        [JsonPropertyName("id")]
        public YouTubeVideoId Id { get; set; }

        [JsonPropertyName("snippet")]
        public YouTubeSnippet Snippet { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeVideoId
    {
        [JsonPropertyName("videoId")]
        public string VideoId { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeSnippet
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("thumbnails")]
        public YouTubeThumbnails Thumbnails { get; set; }

        [JsonPropertyName("channelTitle")]
        public string ChannelTitle { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeThumbnails
    {
        [JsonPropertyName("default")]
        public YouTubeThumbnail Default { get; set; }

        [JsonPropertyName("medium")]
        public YouTubeThumbnail Medium { get; set; }

        [JsonPropertyName("high")]
        public YouTubeThumbnail High { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeThumbnail
    {
        [JsonPropertyName("url")]
        public string Url { get; set; }
    }

    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
    public class YouTubeVideo
    {
        [Display(Name = nameof(AppResources.TitleLabel), ResourceType = typeof(AppResources))]
        public string Title { get; set; }
        public string Description { get; set; }
        public string Thumbnail { get; set; }

        [Display(Name = nameof(AppResources.TitleLabel), ResourceType = typeof(AppResources))]
        public string Link { get; set; }

        [Display(Name = nameof(AppResources.ChannelLabel), ResourceType = typeof(AppResources))]
        public string ChannelTitle { get; set; }
    }
}
