document.querySelectorAll('[data-notification-filter]').forEach(button => {
    button.addEventListener('click', () => {
        const filter = button.dataset.notificationFilter;
        document.querySelectorAll('[data-notification-filter]').forEach(item => {
            const active = item === button;
            item.classList.toggle('active', active);
            item.setAttribute('aria-pressed', String(active));
        });

        document.querySelectorAll('[data-notification-read]').forEach(card => {
            card.hidden = filter !== 'all' && card.dataset.notificationRead !== filter;
        });
    });
});
