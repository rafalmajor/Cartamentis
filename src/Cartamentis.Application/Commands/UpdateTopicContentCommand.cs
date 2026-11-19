using System;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands
{
    /// <summary>
    /// Command to update the content of a topic.
    /// </summary>
    public class UpdateTopicContentCommand : IApplicationCommand
    {
        /// <summary>
        /// Gets the ID of the topic to update.
        /// </summary>
        public TopicId TopicId { get; }

        /// <summary>
        /// Gets the new content for the topic.
        /// </summary>
        public string NewContent { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateTopicContentCommand"/> class.
        /// </summary>
        /// <param name="topicId">The ID of the topic to update.</param>
        /// <param name="newContent">The new content for the topic.</param>
        public UpdateTopicContentCommand(TopicId topicId, string newContent)
        {
            TopicId = topicId;
            NewContent = newContent ?? throw new ArgumentNullException(nameof(newContent));
        }
    }
}