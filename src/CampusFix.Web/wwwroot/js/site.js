// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
const navigationToggle = document.querySelector('.navbar-toggler');
const primaryNavigation = document.querySelector('#primaryNavigation');

if (navigationToggle && primaryNavigation) {
    document.documentElement.classList.add('js-enabled');
    navigationToggle.hidden = false;
    navigationToggle.addEventListener('click', () => {
        const isExpanded = navigationToggle.getAttribute('aria-expanded') === 'true';
        navigationToggle.setAttribute('aria-expanded', String(!isExpanded));
        primaryNavigation.classList.toggle('is-open', !isExpanded);
    });
}

const mobileNavigationToggle = document.querySelector('.mobile-nav-toggle');
const appSidebar = document.querySelector('#appSidebar');
const sidebarBackdrop = document.querySelector('.sidebar-backdrop');

function setSidebarOpen(isOpen) {
    if (!mobileNavigationToggle || !appSidebar) return;
    appSidebar.classList.toggle('is-open', isOpen);
    document.body.classList.toggle('nav-open', isOpen);
    mobileNavigationToggle.setAttribute('aria-expanded', String(isOpen));
    mobileNavigationToggle.setAttribute('aria-label', isOpen ? 'Close navigation' : 'Open navigation');
}

mobileNavigationToggle?.addEventListener('click', () => {
    setSidebarOpen(mobileNavigationToggle.getAttribute('aria-expanded') !== 'true');
});
sidebarBackdrop?.addEventListener('click', () => setSidebarOpen(false));
document.addEventListener('keydown', event => {
    if (event.key === 'Escape') setSidebarOpen(false);
});
