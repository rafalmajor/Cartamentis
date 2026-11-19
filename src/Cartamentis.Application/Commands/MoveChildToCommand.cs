using System;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands
{
    /// <summary>
    /// Command to move a child topic to a new parent.
    /// </summary>
    public class MoveChildToCommand : IApplicationCommand
    {
        /// <summary>
        /// Gets the ID of the child topic to move.
        /// </summary>
        public TopicId ChildId { get; }

        /// <summary>
        /// Gets the ID of the new parent topic.
        /// </summary>
        public TopicId NewParentId { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MoveChildToCommand"/> class.
        /// </summary>
        /// <param name="childId">The ID of the child topic to move.</param>
        /// <param name="newParentId">The ID of the new parent topic.</param>
        public MoveChildToCommand(TopicId childId, TopicId newParentId)
        {
            ChildId = childId;
            NewParentId = newParentId;
        }
    }
}