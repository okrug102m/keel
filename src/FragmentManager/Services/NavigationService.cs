using System;
using System.Collections.Generic;
using Autofac;
using Autofac.Core.Lifetime;
using FragmentManager.Abstractions;

namespace FragmentManager.Services
{
  /// <inheritdoc />
  public class NavigationService : INavigationService
  {
    private readonly ILifetimeScope navigationLifetimeScope;
    private readonly Stack<NavigationElement> stack = new Stack<NavigationElement>(20);

    public NavigationService(ILifetimeScope navigationLifetimeScope)
    {
      this.navigationLifetimeScope = navigationLifetimeScope
        ?? throw new ArgumentNullException(nameof(navigationLifetimeScope));
      navigationLifetimeScope.CurrentScopeEnding += NavigationLifetimeScopeEnding;
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => stack.Count > 1;

    private NavigationElement? Current => stack.Count == 0 ? null : stack.Peek();

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
      if (!saveHistory)
      {
        while (stack.Count > 0)
          ReleaseCurrentElement();
      }

      Current?.Pause();

      var element = NavigationElement.Create<T>(navigationLifetimeScope.BeginLifetimeScope(typeof(T).Name));
      stack.Push(element);
      element.ViewModel.OnCreated();
      Navigated?.Invoke(element.ViewModel);
    }

    public void Back()
    {
      if (!CanGoBack)
        throw new InvalidOperationException("There is no previous screen in the navigation history.");

      ReleaseCurrentElement();
      var element = Current!;
      element.Resume();
      Navigated?.Invoke(element.ViewModel);
    }

    private void NavigationLifetimeScopeEnding(object? sender, LifetimeScopeEndingEventArgs e)
    {
      navigationLifetimeScope.CurrentScopeEnding -= NavigationLifetimeScopeEnding;

      while (stack.Count > 0)
      {
        var element = stack.Pop();
        element.Pause();
        element.ViewModel.OnDestroy();
      }
    }

    private void ReleaseCurrentElement()
    {
      var element = stack.Pop();
      element.Pause();
      element.ViewModel.OnDestroy();
      element.LifetimeScope.Dispose();
    }

    private sealed class NavigationElement
    {
      private bool paused;

      private NavigationElement(ILifetimeScope lifetimeScope, IViewModel viewModel)
      {
        LifetimeScope = lifetimeScope;
        ViewModel = viewModel;
      }

      public ILifetimeScope LifetimeScope { get; }

      public IViewModel ViewModel { get; }

      public static NavigationElement Create<T>(ILifetimeScope lifetimeScope) where T : IViewModel
      {
        try
        {
          return new NavigationElement(lifetimeScope, lifetimeScope.Resolve<T>());
        }
        catch
        {
          lifetimeScope.Dispose();
          throw;
        }
      }

      public void Pause()
      {
        if (paused)
          return;

        paused = true;
        ViewModel.OnPause();
      }

      public void Resume()
      {
        paused = false;
        ViewModel.OnResume();
      }
    }
  }
}
