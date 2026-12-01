/**
 * MainLayout.razor.js - Blazor Interop for Menu Initialization
 * 
 * Uses event delegation to survive Blazor re-renders
 */

export async function initializeMenu() {
  try {
    console.log('MainLayout.razor.js: Initializing menu');
    attachMenuDelegators();
    console.log('MainLayout.razor.js: Menu delegates attached');
  } catch (error) {
    console.error('MainLayout.razor.js: Error:', error);
  }
}

/**
 * Attach event delegators using document-level listeners
 * This survives Blazor re-renders because we listen on the document, not the buttons
 */
function attachMenuDelegators() {
  try {
    console.log('MainLayout.razor.js: Setting up event delegation');

    // Listen for clicks anywhere on document
    document.addEventListener('click', (event) => {
      // Check if the clicked element or its parent has .layout-menu-toggle class
      const toggleButton = event.target.closest('.layout-menu-toggle');

      if (toggleButton) {
        console.log('✓ Menu toggle clicked via delegation');
        event.preventDefault();
        event.stopPropagation();

        // Check if Helpers is available
        if (window.Helpers && typeof window.Helpers.toggleCollapsed === 'function') {
          console.log('✓ Calling Helpers.toggleCollapsed()');
          window.Helpers.toggleCollapsed();
        } else {
          console.error('✗ Helpers.toggleCollapsed not available');
          console.log('Available functions:', Object.keys(window.Helpers || {}));
        }
      }
    }, true); // useCapture = true for maximum compatibility

    console.log('MainLayout.razor.js: Event delegation attached to document');

  } catch (error) {
    console.error('MainLayout.razor.js: Error in attachMenuDelegators:', error);
  }
}

console.log('MainLayout.razor.js: Module loaded');



