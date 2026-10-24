namespace BlazorStorybook;

/// <summary>
/// A node of the story hierarchy built by <see cref="StoryTree"/>.
/// </summary>
/// <remarks>
/// A node is a <i>group</i> when it has children and a <i>leaf</i> when it has none. A group node may also carry
/// a story when a story id equals the group's path (e.g. <c>buttons</c> alongside <c>buttons/primary</c>).
/// </remarks>
public sealed class StoryTreeNode
{
    /// <summary>
    /// Creates a node.
    /// </summary>
    /// <param name="name">The last path segment of the node; empty for the root.</param>
    /// <param name="path">The slash-separated path from the root; empty for the root.</param>
    /// <param name="story">The story at this node, or <see langword="null"/> for a group node without one.</param>
    /// <param name="children">The child nodes, in display order.</param>
    internal StoryTreeNode(string name, string path, IStory? story, IReadOnlyList<StoryTreeNode> children)
    {
        Name = name;
        Path = path;
        Story = story;
        Children = children;
    }

    /// <summary>The last path segment of this node (e.g. <c>primary</c>); empty for the root.</summary>
    public string Name { get; }

    /// <summary>The slash-separated path from the root (e.g. <c>buttons/primary</c>); empty for the root.</summary>
    public string Path { get; }

    /// <summary>The story at this node, or <see langword="null"/> for a group node without one.</summary>
    public IStory? Story { get; }

    /// <summary>Child nodes: groups first, then leaves, each ordered alphabetically (ordinal, ignore case).</summary>
    public IReadOnlyList<StoryTreeNode> Children { get; }

    /// <summary>
    /// Enumerates this node and all of its descendants depth-first, parents before their children (pre-order).
    /// </summary>
    /// <returns>This node followed by every descendant in pre-order.</returns>
    public IEnumerable<StoryTreeNode> Flatten()
    {
        yield return this;

        foreach (StoryTreeNode child in Children)
        {
            foreach (StoryTreeNode node in child.Flatten())
            {
                yield return node;
            }
        }
    }
}

/// <summary>
/// Builds a hierarchy of <see cref="StoryTreeNode"/> from story ids by splitting each <see cref="IStory.Id"/> on <c>/</c>.
/// </summary>
public static class StoryTree
{
    /// <summary>
    /// Builds the story hierarchy for all stories currently registered in a catalog.
    /// </summary>
    /// <param name="catalog">The catalog whose stories to arrange.</param>
    /// <returns>A synthetic root node (empty name and path) containing the catalog's stories.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="catalog"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A story id has no segments, or two stories share the same id.</exception>
    public static StoryTreeNode Build(IStoryCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        return Build(catalog.Stories);
    }

    /// <summary>
    /// Builds a story hierarchy from the given stories.
    /// </summary>
    /// <param name="stories">The stories to arrange. Each story's <see cref="IStory.Id"/> is split on <c>/</c>.</param>
    /// <returns>
    /// A synthetic root node (empty name and path). Group nodes are created on demand for every intermediate segment;
    /// a story whose id equals a group's path is attached to that group node.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="stories"/> or one of its elements is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A story id has no segments (e.g. empty or only slashes), or two stories share the same id.</exception>
    public static StoryTreeNode Build(IEnumerable<IStory> stories)
    {
        ArgumentNullException.ThrowIfNull(stories);

        Draft root = new(name: string.Empty, path: string.Empty);

        foreach (IStory story in stories)
        {
            ArgumentNullException.ThrowIfNull(story);

            string[] segments = story.Id.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                throw new ArgumentException($"Story id '{story.Id}' has no path segments.", nameof(stories));
            }

            Draft node = root;
            foreach (string segment in segments)
            {
                if (!node.Children.TryGetValue(segment, out Draft? child))
                {
                    string path = node.Path.Length == 0 ? segment : $"{node.Path}/{segment}";
                    child = new Draft(segment, path);
                    node.Children.Add(segment, child);
                }

                node = child;
            }

            if (node.Story is not null)
            {
                throw new ArgumentException($"Duplicate story id '{story.Id}'.", nameof(stories));
            }

            node.Story = story;
        }

        return root.ToNode();
    }

    /// <summary>Mutable node used while the tree is being assembled; converted to <see cref="StoryTreeNode"/> at the end.</summary>
    private sealed class Draft
    {
        public Draft(string name, string path)
        {
            Name = name;
            Path = path;
        }

        public string Name { get; }

        public string Path { get; }

        public IStory? Story { get; set; }

        // Ignore-case keys match the catalog's case-insensitive id lookup.
        public Dictionary<string, Draft> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

        public StoryTreeNode ToNode()
        {
            List<StoryTreeNode> children = Children.Values
                .Select(child => child.ToNode())
                .OrderBy(node => node.Children.Count == 0 ? 1 : 0)
                .ThenBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new StoryTreeNode(Name, Path, Story, children);
        }
    }
}
