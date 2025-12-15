using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace XrAiAws
{
    public class JsonResponse
    {
        /// <summary>
        /// Sentinel value indicating end of stream (socket closed).
        /// </summary>
        public static readonly JsonResponse EndOfStream = new JsonResponse();

        /// <summary>
        /// True if this is the end-of-stream sentinel.
        /// </summary>
        public bool IsEndOfStream => ReferenceEquals(this, EndOfStream);

        public List<JToken> items { get; private set; }

        // Private constructor for EndOfStream sentinel
        private JsonResponse()
        {
            items = new List<JToken>();
        }

        public JsonResponse(string response, string collector)
        {
            items = new List<JToken>();
            JObject json = JObject.Parse(response);
            var tokens = json.SelectTokens(collector).ToList();
            foreach (JToken token in tokens)
            {
                items.Add(token);
            }
        }
    }
}