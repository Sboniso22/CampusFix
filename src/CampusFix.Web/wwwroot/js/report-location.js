(() => {
  const campus = document.getElementById('campus');
  const location = document.getElementById('location');
  if (!campus || !location) return;
  campus.addEventListener('change', async () => {
    location.replaceChildren(new Option('Choose a location', ''));
    if (!campus.value) return;
    location.disabled = true;
    try {
      const response = await fetch(`/Reports/Locations?campusId=${encodeURIComponent(campus.value)}`, { headers: { Accept: 'application/json' } });
      if (!response.ok) return;
      for (const item of await response.json()) location.add(new Option(item.name, item.id));
    } finally { location.disabled = false; }
  });
})();
