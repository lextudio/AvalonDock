using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AvalonDock.Layout;

namespace AvalonDock.Controls
{
	/// <summary>
	/// Provides helper members for focus Element Manager.
	/// </summary>
	internal static class FocusElementManager
	{
		private static List<DockingManager> _managers = new List<DockingManager>();
		private static FullWeakDictionary<ILayoutElement, IInputElement> _modelFocusedElement = new FullWeakDictionary<ILayoutElement, IInputElement>();
		private static WeakDictionary<ILayoutElement, IntPtr> _modelFocusedWindowHandle = new WeakDictionary<ILayoutElement, IntPtr>();
		private static WeakReference _lastFocusedElement;
		private static WindowHookHandler _windowHandler = null;
		private static DispatcherOperation _setFocusAsyncOperation;
		private static WeakReference _lastFocusedElementBeforeEnterMenuMode = null;

		/// <summary>
		/// Sets the setup Focus Management.
		/// </summary>
		/// <param name="manager">The manager.</param>
		internal static void SetupFocusManagement(DockingManager manager)
		{
			if (_managers.Count == 0)
			{
				// InputManager.Current.EnterMenuMode += new EventHandler(InputManager_EnterMenuMode);
				// InputManager.Current.LeaveMenuMode += new EventHandler(InputManager_LeaveMenuMode);
				_windowHandler = new WindowHookHandler();
				_windowHandler.FocusChanged += new EventHandler<FocusChangeEventArgs>(WindowFocusChanging);
				// _windowHandler.Activate += new EventHandler<WindowActivateEventArgs>(WindowActivating);
				_windowHandler.Attach();
				if (Application.Current != null)
				{
					// Application.Current.Exit += new ExitEventHandler( Current_Exit );
					// Application.Current.Dispatcher.Invoke(new Action(() => Application.Current.Exit += new ExitEventHandler(Current_Exit)));
					var disp = Application.Current.Dispatcher;
					Action subscribeToExitAction = new Action(() => Application.Current.Exit += new ExitEventHandler(Current_Exit));
					if (disp.CheckAccess())
					{
						// if we are already on the dispatcher thread we don't need to call Invoke/BeginInvoke
						subscribeToExitAction();
					}
					else
					{
						// For resolve issue "System.InvalidOperationException: Cannot perform this operation while dispatcher processing is suspended." make async subscribing instead of sync subscribing.
						int disableProcessingCount = (int?)typeof(Dispatcher).GetField("_disableProcessingCount", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(disp) ?? 0;

						if (disableProcessingCount == 0)
							disp.Invoke(subscribeToExitAction);
						else
							disp.BeginInvoke(subscribeToExitAction);
					}
				}
			}

			manager.PreviewGotKeyboardFocus += new KeyboardFocusChangedEventHandler(manager_PreviewGotKeyboardFocus);
			_managers.Add(manager);
		}

		/// <summary>
		/// Executes the finalize Focus Management operation.
		/// </summary>
		/// <param name="manager">The manager.</param>
		internal static void FinalizeFocusManagement(DockingManager manager)
		{
			manager.PreviewGotKeyboardFocus -= new KeyboardFocusChangedEventHandler(manager_PreviewGotKeyboardFocus);
			_managers.Remove(manager);

			if (_managers.Count == 0)
			{
				// InputManager.Current.EnterMenuMode -= new EventHandler(InputManager_EnterMenuMode);
				// InputManager.Current.LeaveMenuMode -= new EventHandler(InputManager_LeaveMenuMode);
				if (_windowHandler != null)
				{
					_windowHandler.FocusChanged -= new EventHandler<FocusChangeEventArgs>(WindowFocusChanging);
					// _windowHandler.Activate -= new EventHandler<WindowActivateEventArgs>(WindowActivating);
					_windowHandler.Detach();
					_windowHandler = null;
				}
			}
		}

		/// <summary>
		/// Gets the get Last Focused Element.
		/// </summary>
		/// <param name="model">The model.</param>
		/// <returns>The requested value.</returns>
		internal static IInputElement GetLastFocusedElement(ILayoutElement model)
		{
			IInputElement objectWithFocus;
			if (_modelFocusedElement.GetValue(model, out objectWithFocus))
				return objectWithFocus;

			return null;
		}

		/// <summary>
		/// Gets the get Last Window Handle.
		/// </summary>
		/// <param name="model">The model.</param>
		/// <returns>The requested value.</returns>
		internal static IntPtr GetLastWindowHandle(ILayoutElement model)
		{
			IntPtr handleWithFocus;
			if (_modelFocusedWindowHandle.GetValue(model, out handleWithFocus))
				return handleWithFocus;

			return IntPtr.Zero;
		}

		/// <summary>
		/// Sets the set Focus On Last Element.
		/// </summary>
		/// <param name="model">The model.</param>
		/// <returns>true when the element that had the focus last has it again.</returns>
		internal static bool SetFocusOnLastElement(ILayoutElement model)
		{
			bool focused = false;
			IInputElement objectToFocus;
			if (_modelFocusedElement.GetValue(model, out objectToFocus))
			{
				focused = objectToFocus == Keyboard.Focus(objectToFocus);
			}

			IntPtr handleToFocus;
			if (_modelFocusedWindowHandle.GetValue(model, out handleToFocus))
				focused = IntPtr.Zero != Win32Helper.SetFocus(handleToFocus);

			if (focused)
			{
				_lastFocusedElement = new WeakReference(model);
			}

			return focused;
		}

		/// <summary>Whether a press floats a docked title or tab, or docks a floating one: a double click with Ctrl, as in Visual Studio.</summary>
		/// <param name="e">The press of the mouse button.</param>
		/// <returns><see langword="true"/> for the second press of the double click.</returns>
		internal static bool IsToggleFloatingPress(MouseButtonEventArgs e) =>
			e.ChangedButton == MouseButton.Left && e.ClickCount == 2 && (Keyboard.Modifiers & ModifierKeys.Control) != 0;

		/// <summary>
		/// Activates the content of a tab that is pressed. When the tab is selected already the press ends here: the
		/// <see cref="System.Windows.Controls.TabItem"/> around it would give the keyboard to the frame of the content,
		/// where typed text is lost.
		/// </summary>
		/// <param name="model">The content of the tab.</param>
		/// <param name="e">The press of the mouse button.</param>
		internal static void PressSelectedTab(LayoutContent model, MouseButtonEventArgs e)
		{
			if (!model.IsSelected) return;
			// Activation sets the focus itself; from elsewhere, such as a tool bar, a press on the active tab brings it back.
			if (!model.IsActive)
				model.IsActive = true;
			else if (!SetFocusOnLastElement(model))
				return; // nothing to go back to: the TabItem finds the first element
			e.Handled = true;
		}

		private static void Current_Exit(object sender, ExitEventArgs e)
		{
			if (Application.Current != null)
				Application.Current.Exit -= new ExitEventHandler(Current_Exit);

			if (_windowHandler != null)
			{
				_windowHandler.FocusChanged -= new EventHandler<FocusChangeEventArgs>(WindowFocusChanging);
				// _windowHandler.Activate -= new EventHandler<WindowActivateEventArgs>(WindowActivating);
				_windowHandler.Detach();
				_windowHandler = null;
			}
		}

		private static void manager_PreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
		{
			var focusedElement = e.NewFocus as Visual;
			if (focusedElement != null &&
				!(focusedElement is LayoutAnchorableTabItem || focusedElement is LayoutDocumentTabItem))
			// Avoid tracking focus for elements like this
			{
				var parentAnchorable = focusedElement.FindVisualAncestor<LayoutAnchorableControl>();
				if (parentAnchorable != null)
				{
					_modelFocusedElement[parentAnchorable.Model] = e.NewFocus;
				}
				else
				{
					var parentDocument = focusedElement.FindVisualAncestor<LayoutDocumentControl>();
					if (parentDocument != null)
					{
						_modelFocusedElement[parentDocument.Model] = e.NewFocus;
					}
				}
			}
		}

		private static void WindowFocusChanging(object sender, FocusChangeEventArgs e)
		{
			foreach (var manager in _managers)
			{
				// The hook hears the windows of its own thread only, and a manager in a window of another thread may not be touched here.
				if (!manager.CheckAccess())
					continue;

				var hostContainingFocusedHandle = manager.FindLogicalChildren<HwndHost>().FirstOrDefault(hw => Win32Helper.IsChild(hw.Handle, e.GotFocusWinHandle));

				if (hostContainingFocusedHandle != null)
				{
					var parentAnchorable = hostContainingFocusedHandle.FindVisualAncestor<LayoutAnchorableControl>();
					if (parentAnchorable != null)
					{
						_modelFocusedWindowHandle[parentAnchorable.Model] = e.GotFocusWinHandle;
						if (parentAnchorable.Model != null)
							parentAnchorable.Model.IsActive = true;
					}
					else
					{
						var parentDocument = hostContainingFocusedHandle.FindVisualAncestor<LayoutDocumentControl>();
						if (parentDocument != null)
						{
							_modelFocusedWindowHandle[parentDocument.Model] = e.GotFocusWinHandle;
							if (parentDocument.Model != null)
								parentDocument.Model.IsActive = true;
						}
					}
				}
			}
		}

		private static void WindowActivating(object sender, WindowActivateEventArgs e)
		{
			if (Keyboard.FocusedElement == null &&
				_lastFocusedElement != null &&
				_lastFocusedElement.IsAlive)
			{
				var elementToSetFocus = _lastFocusedElement.Target as ILayoutElement;
				if (elementToSetFocus != null)
				{
					var manager = elementToSetFocus.Root.Manager;
					if (manager == null)
						return;

					IntPtr parentHwnd;
					if (!manager.GetParentWindowHandle(out parentHwnd))
						return;

					if (e.HwndActivating != parentHwnd)
						return;

					_setFocusAsyncOperation = Dispatcher.CurrentDispatcher.BeginInvoke(
						new Action(() =>
				  {
					  try
					  {
						  SetFocusOnLastElement(elementToSetFocus);
					  }
					  finally
					  {
						  _setFocusAsyncOperation = null;
					  }
				  }), DispatcherPriority.Input);
				}
			}
		}

		private static void InputManager_EnterMenuMode(object sender, EventArgs e)
		{
			if (Keyboard.FocusedElement == null)
				return;

			var lastfocusDepObj = Keyboard.FocusedElement as DependencyObject;
			if (lastfocusDepObj.FindLogicalAncestor<DockingManager>() == null)
			{
				_lastFocusedElementBeforeEnterMenuMode = null;
				return;
			}

			_lastFocusedElementBeforeEnterMenuMode = new WeakReference(Keyboard.FocusedElement);
		}

		private static void InputManager_LeaveMenuMode(object sender, EventArgs e)
		{
			if (_lastFocusedElementBeforeEnterMenuMode != null &&
				_lastFocusedElementBeforeEnterMenuMode.IsAlive)
			{
				var lastFocusedInputElement = _lastFocusedElementBeforeEnterMenuMode.GetValueOrDefault<UIElement>();
				if (lastFocusedInputElement != null)
				{
					if (lastFocusedInputElement != Keyboard.Focus(lastFocusedInputElement))
						Debug.WriteLine("Unable to activate the element");
				}
			}
		}
	}
}