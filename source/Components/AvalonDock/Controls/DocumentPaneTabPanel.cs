using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using AvalonDock.Layout;

namespace AvalonDock.Controls
{
	/// <summary>
	/// Represents the document Pane Tab Panel.
	/// </summary>
	public class DocumentPaneTabPanel : Panel
	{
		/// <summary><see cref="WrapTabs"/> dependency property.</summary>
		public static readonly DependencyProperty WrapTabsProperty = DependencyProperty.Register(nameof(WrapTabs), typeof(bool), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets a value indicating whether gets or sets whether tabs wrap onto additional rows when they do not fit within the available width.
		/// </summary>
		public bool WrapTabs
		{
			get => (bool)GetValue(WrapTabsProperty);
			set => SetValue(WrapTabsProperty, value);
		}

		/// <summary><see cref="PinnedTabsInSeparateRow"/> dependency property.</summary>
		public static readonly DependencyProperty PinnedTabsInSeparateRowProperty = DependencyProperty.Register(nameof(PinnedTabsInSeparateRow), typeof(bool), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets a value indicating whether the pinned tabs are shown in rows of their own, above the other tabs.
		/// Unless a value is set, it follows <see cref="DockingManager.DocumentPinnedTabsInSeparateRow"/>.
		/// </summary>
		public bool PinnedTabsInSeparateRow
		{
			get => (bool)GetValue(PinnedTabsInSeparateRowProperty);
			set => SetValue(PinnedTabsInSeparateRowProperty, value);
		}

		/// <summary><see cref="TabsPlacement"/> dependency property.</summary>
		public static readonly DependencyProperty TabsPlacementProperty = DependencyProperty.Register(nameof(TabsPlacement), typeof(Dock), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(Dock.Top, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets the side of the document pane the panel is on. On the left or the right the tabs are
		/// listed one below the other, each as wide as the panel; otherwise they are laid out in rows.
		/// A theme whose pane template can put the panel on a side binds this to
		/// <see cref="DockingManager.DocumentTabsPlacement"/>.
		/// </summary>
		public Dock TabsPlacement
		{
			get => (Dock)GetValue(TabsPlacementProperty);
			set => SetValue(TabsPlacementProperty, value);
		}

		/// <summary><see cref="MinTabWidth"/> dependency property.</summary>
		public static readonly DependencyProperty MinTabWidthProperty = DependencyProperty.Register(nameof(MinTabWidth), typeof(double), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets the least width of a tab in the rows above the documents. Unless a value is set, it follows
		/// <see cref="DockingManager.DocumentTabMinWidth"/>. The tabs of a list on the left or the right are not limited.
		/// </summary>
		public double MinTabWidth
		{
			get => (double)GetValue(MinTabWidthProperty);
			set => SetValue(MinTabWidthProperty, value);
		}

		/// <summary><see cref="MaxTabWidth"/> dependency property.</summary>
		public static readonly DependencyProperty MaxTabWidthProperty = DependencyProperty.Register(nameof(MaxTabWidth), typeof(double), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(double.PositiveInfinity, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets the greatest width of a tab in the rows above the documents. Unless a value is set, it follows
		/// <see cref="DockingManager.DocumentTabMaxWidth"/>. The tabs of a list on the left or the right are not limited.
		/// </summary>
		public double MaxTabWidth
		{
			get => (double)GetValue(MaxTabWidthProperty);
			set => SetValue(MaxTabWidthProperty, value);
		}

		/// <summary><see cref="ListSort"/> dependency property.</summary>
		public static readonly DependencyProperty ListSortProperty = DependencyProperty.Register(nameof(ListSort), typeof(DocumentTabListSort), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(DocumentTabListSort.None, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets the order of the tabs in a list on a side. Unless a value is set, it follows
		/// <see cref="DockingManager.DocumentTabListSort"/>.
		/// </summary>
		public DocumentTabListSort ListSort
		{
			get => (DocumentTabListSort)GetValue(ListSortProperty);
			set => SetValue(ListSortProperty, value);
		}

		/// <summary><see cref="GroupList"/> dependency property.</summary>
		public static readonly DependencyProperty GroupListProperty = DependencyProperty.Register(nameof(GroupList), typeof(bool), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Gets or sets a value indicating whether the tabs in a list on a side are grouped by
		/// <see cref="LayoutContent.TabGroup"/>. Unless a value is set, it follows <see cref="DockingManager.GroupDocumentTabList"/>.
		/// </summary>
		public bool GroupList
		{
			get => (bool)GetValue(GroupListProperty);
			set => SetValue(GroupListProperty, value);
		}

		/// <summary><see cref="GroupHeaderForeground"/> dependency property.</summary>
		public static readonly DependencyProperty GroupHeaderForegroundProperty = DependencyProperty.Register(nameof(GroupHeaderForeground), typeof(Brush), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

		/// <summary>
		/// Gets or sets the brush of the group headers the panel draws in a grouped list (<see cref="GroupList"/>).
		/// Without a value the headers use the text color the panel inherits.
		/// </summary>
		public Brush GroupHeaderForeground
		{
			get => (Brush)GetValue(GroupHeaderForegroundProperty);
			set => SetValue(GroupHeaderForegroundProperty, value);
		}

		/// <summary>
		/// Gets the group headers the list shows at the moment, each with its bounds in the panel, from top to bottom.
		/// Empty unless the panel lists grouped tabs on a side.
		/// </summary>
		public IReadOnlyList<KeyValuePair<string, Rect>> ListGroupHeaders => _groupHeaders.ToList();

		private readonly List<KeyValuePair<string, Rect>> _groupHeaders = new List<KeyValuePair<string, Rect>>();

		// What an ordered list reads from a tab's content. Bound on each tab so that a change of either
		// lays the list out again; the values themselves are read from the content.
		private static readonly DependencyProperty ListTitleProperty = DependencyProperty.RegisterAttached("ListTitle", typeof(string), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

		private static readonly DependencyProperty ListGroupProperty = DependencyProperty.RegisterAttached("ListGroup", typeof(string), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

		private bool IsTabList => TabsPlacement == Dock.Left || TabsPlacement == Dock.Right;

		private bool IsOrderedTabList => IsTabList && (GroupList || ListSort != DocumentTabListSort.None);

		// Pinning a tab that is already in front does not reorder the children, so the number of
		// pinned tabs is what tells the panel that its rows have changed.
		private static readonly DependencyProperty PinnedTabsCountProperty = DependencyProperty.Register("PinnedTabsCount", typeof(int), typeof(DocumentPaneTabPanel),
			new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

		/// <summary>
		/// Initializes a new instance of the <see cref="DocumentPaneTabPanel"/> class.
		/// </summary>
		public DocumentPaneTabPanel()
		{
			this.FlowDirection = System.Windows.FlowDirection.LeftToRight;
		}

		/// <inheritdoc/>
		protected override void OnInitialized(EventArgs e)
		{
			base.OnInitialized(e);

			// The panel sits in the template of a LayoutDocumentPaneControl, in every theme. Its templated
			// parent is known by now, and is bound as the source because it is not a property a binding
			// could follow.
			if (TemplatedParent == null) return;
			if (ReadLocalValue(PinnedTabsInSeparateRowProperty) == DependencyProperty.UnsetValue)
				SetBinding(PinnedTabsInSeparateRowProperty, new Binding("Model.Root.Manager.DocumentPinnedTabsInSeparateRow") { Source = TemplatedParent });
			SetBinding(PinnedTabsCountProperty, new Binding("Model.PinnedChildrenCount") { Source = TemplatedParent });
			if (ReadLocalValue(ListSortProperty) == DependencyProperty.UnsetValue)
				SetBinding(ListSortProperty, new Binding("Model.Root.Manager.DocumentTabListSort") { Source = TemplatedParent, FallbackValue = DocumentTabListSort.None });
			if (ReadLocalValue(GroupListProperty) == DependencyProperty.UnsetValue)
				SetBinding(GroupListProperty, new Binding("Model.Root.Manager.GroupDocumentTabList") { Source = TemplatedParent, FallbackValue = false });
			if (ReadLocalValue(MinTabWidthProperty) == DependencyProperty.UnsetValue)
				SetBinding(MinTabWidthProperty, new Binding("Model.Root.Manager.DocumentTabMinWidth") { Source = TemplatedParent, FallbackValue = 0.0 });
			if (ReadLocalValue(MaxTabWidthProperty) == DependencyProperty.UnsetValue)
				SetBinding(MaxTabWidthProperty, new Binding("Model.Root.Manager.DocumentTabMaxWidth") { Source = TemplatedParent, FallbackValue = double.PositiveInfinity });
		}

		// The limits are given to the tabs themselves, so that every layout below measures and arranges tabs
		// that already have them. A list on a side makes every tab as wide as the list instead.
		private void ApplyTabWidthLimits()
		{
			var min = IsTabList ? 0.0 : MinTabWidth;
			var max = IsTabList ? double.PositiveInfinity : Math.Max(MaxTabWidth, min);
			foreach (UIElement child in Children)
			{
				if (!(child is FrameworkElement tab)) continue;
				if (tab.MinWidth != min) tab.SetCurrentValue(MinWidthProperty, min);
				if (tab.MaxWidth != max) tab.SetCurrentValue(MaxWidthProperty, max);
			}
		}

		/// <inheritdoc/>
		protected override Size MeasureOverride(Size availableSize)
		{
			ApplyTabWidthLimits();
			if (IsTabList)
			{
				foreach (UIElement child in Children)
					child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

				var tabs = VisibleTabs();
				var listWidth = tabs.Count == 0 ? 0.0 : tabs.Max(tab => tab.DesiredSize.Width);
				var listHeight = tabs.Sum(tab => tab.DesiredSize.Height);
				if (IsOrderedTabList)
				{
					FollowListKeys();
					listHeight += OrderedListRows(tabs, out _).Count(row => row.Value == null) * GroupHeaderHeight();
				}

				return new Size(Math.Min(listWidth, availableSize.Width), Math.Min(listHeight, availableSize.Height));
			}

			if (SplitPinnedTabs(out var pinnedTabs, out var otherTabs))
			{
				foreach (UIElement child in Children)
					child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

				var pinnedSize = MeasureWrappedTabs(pinnedTabs, availableSize.Width);
				var othersSize = WrapTabs ? MeasureWrappedTabs(otherTabs, availableSize.Width) : MeasureTabLine(otherTabs);
				return new Size(Math.Min(Math.Max(pinnedSize.Width, othersSize.Width), availableSize.Width), pinnedSize.Height + othersSize.Height);
			}

			if (WrapTabs)
			{
				foreach (UIElement child in Children)
					child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

				return MeasureWrappedTabs(VisibleTabs(), availableSize.Width);
			}

			Size desideredSize = new Size();
			foreach (FrameworkElement child in Children)
			{
				child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
				desideredSize.Width += child.DesiredSize.Width;

				desideredSize.Height = Math.Max(desideredSize.Height, child.DesiredSize.Height);
			}

			return new Size(Math.Min(desideredSize.Width, availableSize.Width), desideredSize.Height);
		}

		/// <inheritdoc/>
		protected override Size ArrangeOverride(Size finalSize)
		{
			var arranged = ArrangeTabs(finalSize);
			ArrangeAgainForHiddenSelectedTab();
			return arranged;
		}

		// The selected tab the panel last asked another arrange pass for, so that a tab that cannot be
		// brought into view (it is first already and still does not fit) is asked for only once.
		private LayoutContent _hiddenSelectedContent;

		/// <summary>
		/// A selected tab is moved to the front only once it is hidden, so the pass that hides it (the tabs
		/// became wider, or the pane narrower) leaves the selected document without a tab. That pass asks
		/// for another one, which brings the tab into view, instead of waiting for whatever lays the panel
		/// out next.
		/// </summary>
		private void ArrangeAgainForHiddenSelectedTab()
		{
			LayoutContent hiddenSelected = null;
			foreach (UIElement child in Children)
			{
				if (child.Visibility != Visibility.Hidden) continue;
				var content = ContentOf(child);
				if (content != null && content.IsSelected)
				{
					hiddenSelected = content;
					break;
				}
			}

			if (hiddenSelected != null && !ReferenceEquals(hiddenSelected, _hiddenSelectedContent))
				Dispatcher.BeginInvoke(new Action(InvalidateArrange), System.Windows.Threading.DispatcherPriority.Loaded);
			_hiddenSelectedContent = hiddenSelected;
		}

		private Size ArrangeTabs(Size finalSize)
		{
			if (IsOrderedTabList)
			{
				ArrangeOrderedTabList(VisibleTabs(), finalSize);
				return finalSize;
			}

			if (_groupHeaders.Count > 0)
			{
				_groupHeaders.Clear();
				InvalidateVisual();
			}

			if (IsTabList)
				return ArrangeTabList(VisibleTabs(), finalSize) ? finalSize : ArrangeTabs(finalSize);

			if (SplitPinnedTabs(out var pinnedTabs, out var otherTabs))
			{
				// The pinned tabs have rows of their own, in which they are all shown; the other tabs
				// follow below, laid out as they would be without pinned tabs.
				var top = ArrangeWrappedTabs(pinnedTabs, 0.0, finalSize.Width);
				if (WrapTabs)
					ArrangeWrappedTabs(otherTabs, top, finalSize.Width);
				else if (!ArrangeTabLine(otherTabs, top, finalSize.Width, Math.Max(finalSize.Height - top, 0.0)))
					return ArrangeTabs(finalSize);

				return finalSize;
			}

			if (WrapTabs)
			{
				ArrangeWrappedTabs(VisibleTabs(), 0.0, finalSize.Width);
				return finalSize;
			}

			return ArrangeTabLine(VisibleTabs(), 0.0, finalSize.Width, finalSize.Height) ? finalSize : ArrangeTabs(finalSize);
		}

		private static LayoutContent ContentOf(UIElement tab) => (tab as ContentControl)?.Content as LayoutContent;

		private List<UIElement> VisibleTabs() => Children.Cast<UIElement>().Where(ch => ch.Visibility != System.Windows.Visibility.Collapsed).ToList();

		/// <summary>
		/// Separates the pinned tabs from the others when they are shown in rows of their own, which
		/// needs tabs of both kinds.
		/// </summary>
		private bool SplitPinnedTabs(out List<UIElement> pinnedTabs, out List<UIElement> otherTabs)
		{
			pinnedTabs = null;
			otherTabs = null;
			if (!PinnedTabsInSeparateRow) return false;

			var tabs = VisibleTabs();
			pinnedTabs = tabs.Where(tab => ContentOf(tab)?.IsPinned == true).ToList();
			if (pinnedTabs.Count == 0 || pinnedTabs.Count == tabs.Count) return false;
			otherTabs = tabs.Except(pinnedTabs).ToList();
			return true;
		}

		private static Size MeasureTabLine(List<UIElement> tabs)
			=> new Size(tabs.Sum(tab => tab.DesiredSize.Width), tabs.Count == 0 ? 0.0 : tabs.Max(tab => tab.DesiredSize.Height));

		/// <summary>
		/// Arranges tabs on one line and hides those that do not fit.
		/// </summary>
		/// <returns><see langword="false"/> when the children were reordered to bring the selected tab
		/// into view, so the panel has to be arranged again.</returns>
		private bool ArrangeTabLine(List<UIElement> visibleChildren, double top, double width, double height)
		{
			// The preview tab is always shown, at the far end of the panel: the other tabs share what
			// is left of the width.
			var previewTab = visibleChildren.OfType<TabItem>().LastOrDefault(tab => tab.Content is LayoutContent content && content.IsPreview);
			var previewWidth = previewTab == null ? 0.0 : Math.Min(previewTab.DesiredSize.Width, width);
			var tabsWidth = width - previewWidth;
			if (previewTab != null)
			{
				previewTab.Visibility = System.Windows.Visibility.Visible;
				previewTab.Arrange(new Rect(tabsWidth, top, previewWidth, height));
			}

			var offset = 0.0;
			var skipAllOthers = false;
			foreach (TabItem doc in visibleChildren)
			{
				if (ReferenceEquals(doc, previewTab)) continue;

				if (skipAllOthers || offset + doc.DesiredSize.Width > tabsWidth)
				{
					bool isLayoutContentSelected = false;
					var layoutContent = doc.Content as LayoutContent;

					if (layoutContent != null)
						isLayoutContentSelected = layoutContent.IsSelected;

					if (isLayoutContentSelected && !doc.IsVisible)
					{
						var parentContainer = layoutContent.Parent as ILayoutContainer;
						var parentSelector = layoutContent.Parent as ILayoutContentSelector;
						var parentPane = layoutContent.Parent as ILayoutPane;
						int contentIndex = parentSelector.IndexOf(layoutContent);

						// Pinned tabs stay in front: only a pinned tab may take the first place, any other
						// selected tab is brought to the front of the unpinned ones.
						var firstIndex = !layoutContent.IsPinned && parentPane is LayoutDocumentPane documentPane
							? documentPane.PinnedChildrenCount
							: 0;
						if (contentIndex > firstIndex &&
							parentContainer.ChildrenCount > 1)
						{
							parentPane.MoveChild(contentIndex, firstIndex);
							parentSelector.SelectedContentIndex = firstIndex;
							return false;
						}
					}

					doc.Visibility = System.Windows.Visibility.Hidden;
					skipAllOthers = true;
				}
				else
				{
					doc.Visibility = System.Windows.Visibility.Visible;
					doc.Arrange(new Rect(offset, top, doc.DesiredSize.Width, height));
					offset += doc.ActualWidth + doc.Margin.Left + doc.Margin.Right;
				}
			}

			return true;
		}

		/// <summary>
		/// Arranges tabs one below the other, each as wide as the panel, and hides those that do not fit.
		/// </summary>
		/// <returns><see langword="false"/> when the children were reordered to bring the selected tab
		/// into view, so the panel has to be arranged again.</returns>
		private static bool ArrangeTabList(List<UIElement> visibleChildren, Size finalSize)
		{
			// The preview tab is always shown, below the tabs that fit above it.
			var previewTab = visibleChildren.LastOrDefault(tab => ContentOf(tab)?.IsPreview == true);
			var previewHeight = previewTab == null ? 0.0 : Math.Min(previewTab.DesiredSize.Height, finalSize.Height);
			var tabsHeight = finalSize.Height - previewHeight;

			var offset = 0.0;
			var skipAllOthers = false;
			foreach (var tab in visibleChildren)
			{
				if (ReferenceEquals(tab, previewTab)) continue;

				if (skipAllOthers || offset + tab.DesiredSize.Height > tabsHeight)
				{
					var layoutContent = ContentOf(tab);
					if (layoutContent != null && layoutContent.IsSelected && !tab.IsVisible && layoutContent.Parent is LayoutDocumentPane pane)
					{
						var contentIndex = pane.Children.IndexOf(layoutContent);
						var firstIndex = layoutContent.IsPinned ? 0 : pane.PinnedChildrenCount;
						if (contentIndex > firstIndex && pane.ChildrenCount > 1)
						{
							pane.MoveChild(contentIndex, firstIndex);
							pane.SelectedContentIndex = firstIndex;
							return false;
						}
					}

					tab.Visibility = Visibility.Hidden;
					skipAllOthers = true;
				}
				else
				{
					tab.Visibility = Visibility.Visible;
					tab.Arrange(new Rect(0.0, offset, finalSize.Width, tab.DesiredSize.Height));
					offset += tab.DesiredSize.Height;
				}
			}

			if (previewTab != null)
			{
				previewTab.Visibility = Visibility.Visible;
				previewTab.Arrange(new Rect(0.0, offset, finalSize.Width, previewHeight));
			}

			return true;
		}

		private void FollowListKeys()
		{
			foreach (UIElement child in Children)
			{
				if (!(child is FrameworkElement tab) || BindingOperations.GetBindingExpression(tab, ListTitleProperty) != null) continue;
				var content = ContentOf(tab);
				if (content == null) continue;
				tab.SetBinding(ListTitleProperty, new Binding(nameof(LayoutContent.Title)) { Source = content });
				tab.SetBinding(ListGroupProperty, new Binding(nameof(LayoutContent.TabGroup)) { Source = content });
			}
		}

		/// <summary>
		/// The rows of an ordered list from top to bottom, without the preview tab: a row with a tab, or a group
		/// header (a null value, the group's name as the key). Pinned tabs come first as they are, then the other
		/// tabs, sorted and grouped as the options say; tabs without a group come before the groups.
		/// </summary>
		private List<KeyValuePair<string, UIElement>> OrderedListRows(List<UIElement> tabs, out UIElement previewTab)
		{
			var preview = tabs.LastOrDefault(tab => ContentOf(tab)?.IsPreview == true);
			previewTab = preview;
			var rows = new List<KeyValuePair<string, UIElement>>();
			var others = new List<UIElement>();
			foreach (var tab in tabs)
			{
				if (ReferenceEquals(tab, preview)) continue;
				if (ContentOf(tab)?.IsPinned == true) rows.Add(new KeyValuePair<string, UIElement>(null, tab));
				else others.Add(tab);
			}

			// OrderBy and GroupBy keep the pane's order among tabs that compare equal.
			IEnumerable<UIElement> ordered = others;
			if (ListSort == DocumentTabListSort.Alphabetical)
				ordered = others.OrderBy(tab => ContentOf(tab)?.Title ?? string.Empty, StringComparer.CurrentCultureIgnoreCase);

			if (!GroupList)
			{
				rows.AddRange(ordered.Select(tab => new KeyValuePair<string, UIElement>(null, tab)));
				return rows;
			}

			var groups = ordered
				.GroupBy(tab => ContentOf(tab)?.TabGroup ?? string.Empty, StringComparer.CurrentCultureIgnoreCase)
				.OrderBy(group => group.Key.Length == 0 ? 0 : 1)
				.ThenBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase);
			foreach (var group in groups)
			{
				if (group.Key.Length > 0) rows.Add(new KeyValuePair<string, UIElement>(group.Key, null));
				rows.AddRange(group.Select(tab => new KeyValuePair<string, UIElement>(null, tab)));
			}

			return rows;
		}

		/// <summary>
		/// Arranges a sorted or grouped list. The rows keep their order, so when the selected tab would not
		/// fit, the list starts at the first row from which it does instead of moving the tab to the front.
		/// </summary>
		private void ArrangeOrderedTabList(List<UIElement> visibleChildren, Size finalSize)
		{
			var rows = OrderedListRows(visibleChildren, out var previewTab);
			var headerHeight = GroupHeaderHeight();
			var heights = rows.Select(row => row.Value == null ? headerHeight : row.Value.DesiredSize.Height).ToList();
			var previewHeight = previewTab == null ? 0.0 : Math.Min(previewTab.DesiredSize.Height, finalSize.Height);
			var tabsHeight = finalSize.Height - previewHeight;

			var first = 0;
			var selected = rows.FindIndex(row => row.Value != null && ContentOf(row.Value)?.IsSelected == true);
			if (selected > 0)
			{
				var used = heights.Take(selected + 1).Sum();
				while (first < selected && used > tabsHeight)
					used -= heights[first++];
			}

			_groupHeaders.Clear();
			var offset = 0.0;
			var full = false;
			for (var i = 0; i < rows.Count; i++)
			{
				var tab = rows[i].Value;
				full = full || offset + heights[i] > tabsHeight;
				if (i < first || full)
				{
					if (tab != null) tab.Visibility = Visibility.Hidden;
					continue;
				}

				var bounds = new Rect(0.0, offset, finalSize.Width, heights[i]);
				if (tab == null)
				{
					_groupHeaders.Add(new KeyValuePair<string, Rect>(rows[i].Key, bounds));
				}
				else
				{
					tab.Visibility = Visibility.Visible;
					tab.Arrange(bounds);
				}

				offset += heights[i];
			}

			if (previewTab != null)
			{
				previewTab.Visibility = Visibility.Visible;
				previewTab.Arrange(new Rect(0.0, offset, finalSize.Width, previewHeight));
			}

			InvalidateVisual();
		}

		private FormattedText GroupHeaderText(string text, double maxWidth)
		{
			var typeface = new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
			var brush = GroupHeaderForeground ?? TextElement.GetForeground(this) ?? Brushes.Black;
			var formatted = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, typeface,
				TextElement.GetFontSize(this), brush, VisualTreeHelper.GetDpi(this).PixelsPerDip)
			{
				MaxLineCount = 1,
				Trimming = TextTrimming.CharacterEllipsis,
			};
			if (maxWidth > 0) formatted.MaxTextWidth = maxWidth;
			return formatted;
		}

		private double GroupHeaderHeight() => Math.Ceiling(GroupHeaderText("Ag", 0.0).Height) + 8.0;

		/// <inheritdoc/>
		protected override void OnRender(DrawingContext dc)
		{
			base.OnRender(dc);
			foreach (var header in _groupHeaders)
			{
				var text = GroupHeaderText(header.Key, Math.Max(header.Value.Width - 12.0, 1.0));
				dc.DrawText(text, new Point(header.Value.X + 6.0, header.Value.Y + Math.Max((header.Value.Height - text.Height) / 2.0, 0.0)));
			}
		}

		private static Size MeasureWrappedTabs(List<UIElement> tabs, double availableWidth)
		{
			double rowWidth = 0;
			double rowHeight = 0;
			double desiredWidth = 0;
			double desiredHeight = 0;

			foreach (var child in tabs)
			{
				var childSize = child.DesiredSize;

				if (!double.IsPositiveInfinity(availableWidth) && rowWidth > 0 && rowWidth + childSize.Width > availableWidth)
				{
					desiredWidth = Math.Max(desiredWidth, rowWidth);
					desiredHeight += rowHeight;
					rowWidth = 0;
					rowHeight = 0;
				}

				rowWidth += childSize.Width;
				rowHeight = Math.Max(rowHeight, childSize.Height);
			}

			desiredWidth = Math.Max(desiredWidth, rowWidth);
			desiredHeight += rowHeight;
			return new Size(Math.Min(desiredWidth, availableWidth), desiredHeight);
		}

		/// <summary>
		/// Arranges tabs in as many rows as they need.
		/// </summary>
		/// <returns>The bottom of the last row.</returns>
		private static double ArrangeWrappedTabs(List<UIElement> tabs, double top, double width)
		{
			double offsetX = 0;
			double offsetY = top;
			double rowHeight = 0;

			foreach (var child in tabs)
			{
				var childSize = child.DesiredSize;
				if (offsetX > 0 && offsetX + childSize.Width > width)
				{
					offsetX = 0;
					offsetY += rowHeight;
					rowHeight = 0;
				}

				child.Visibility = Visibility.Visible;
				child.Arrange(new Rect(offsetX, offsetY, childSize.Width, childSize.Height));
				offsetX += childSize.Width;
				rowHeight = Math.Max(rowHeight, childSize.Height);
			}

			return offsetY + rowHeight;
		}

		/// <inheritdoc/>
		protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
		{
			// if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed &&
			//    LayoutDocumentTabItem.IsDraggingItem())
			// {
			//    var contentModel = LayoutDocumentTabItem.GetDraggingItem().Model;
			//    var manager = contentModel.Root.Manager;
			//    LayoutDocumentTabItem.ResetDraggingItem();
			//    System.Diagnostics.Trace.WriteLine("OnMouseLeave()");

			// manager.StartDraggingFloatingWindowForContent(contentModel);
			// }
			base.OnMouseLeave(e);
		}
	}
}