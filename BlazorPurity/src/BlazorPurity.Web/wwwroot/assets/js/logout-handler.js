/**
 * Handles secure logout and prevents back button access to authorized pages
 */
export async function handleSecureLogout() {
    console.log('Starting secure logout process...');

    // Clear all storage to ensure no cached auth data
    try {
        localStorage.clear();
        sessionStorage.clear();
        // Clear cookies by setting expiration to past
        document.cookie.split(";").forEach((c) => {
            const name = c.split("=")[0].trim();
            document.cookie = `${name}=;expires=Thu, 01 Jan 1970 00:00:00 UTC;path=/;`;
        });
        console.log('Storage and cookies cleared');
    } catch (e) {
        console.error('Error clearing storage:', e);
    }

    // Disable back button by filling history with logout page entries
    // This creates multiple history entries that all point to login,
    // so back button keeps going back to login instead of protected pages
    for (let i = 0; i < 50; i++) {
        window.history.pushState({ page: i, type: 'logout' }, '', '/authentication/logout-redirect');
    }

    console.log('History entries replaced');

    // Now close the Blazor circuit and navigate
    // Using location.replace prevents this navigation from being added to history
    // And it triggers a full page reload which destroys the Blazor circuit
    console.log('Navigating to login...');
    window.location.replace('/authentication/login?loggedOut=true');
}
