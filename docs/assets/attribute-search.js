const search = document.querySelector('.attribute-search');
const article = document.querySelector('#content');
const title = article?.querySelector('h1');

if (search && title) {
  const input = search.querySelector('input');
  const status = search.querySelector('[role="status"]');
  const results = search.querySelector('#attribute-matches');
  const normalize = (text) => text.normalize('NFKC').trim().toLowerCase();
  const entries = Array.from(article.querySelectorAll('h3[id]'))
    .filter((heading) => heading.firstElementChild?.tagName === 'CODE')
    .map((heading) => {
      const name = heading.firstElementChild.textContent;
      const item = document.createElement('li');
      const link = document.createElement('a');
      link.href = '#' + encodeURIComponent(heading.id);
      link.textContent = name;
      item.append(link);
      return { name: normalize(name), item, heading };
    });

  function updateMatches() {
    const query = normalize(input.value).replace(/^\[|\]$/g, '');
    const matches = query ? entries.filter((entry) => entry.name.includes(query)) : [];
    matches.sort((a, b) => Number(b.name.startsWith(query)) - Number(a.name.startsWith(query)));
    results.replaceChildren(...matches.map((match) => match.item));
    results.hidden = matches.length === 0;
    status.textContent = query
      ? (matches.length ? search.dataset.count.replace('{count}', matches.length) : search.dataset.empty)
      : '';
  }

  if (entries.length) {
    for (const entry of entries) entry.heading.tabIndex = -1;
    title.after(search);
    search.hidden = false;
    input.addEventListener('input', updateMatches);
    updateMatches();
  }
}
