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
