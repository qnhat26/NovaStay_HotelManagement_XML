document.addEventListener('submit', e => {
    const text = e.target.dataset.confirm;
    if (text && !window.confirm(text))
        e.preventDefault();
});

document.querySelectorAll('[data-print]').forEach(b =>
    b.addEventListener('click', () => window.print()));

const sidebar = document.getElementById('sidebar'),
    toggle = document.getElementById('menu-toggle');

if (toggle && sidebar) {
    toggle.addEventListener('click', () => sidebar.classList.toggle('open'));
    document.addEventListener('click', e => {
        if (sidebar.classList.contains('open') &&
            !sidebar.contains(e.target) &&
            !toggle.contains(e.target))
            sidebar.classList.remove('open');
    });
}

const search = document.getElementById('live-search');
if (search) {
    let timer, controller;
    const status = document.getElementById('search-status'),
        results = document.getElementById('search-results');

    search.addEventListener('input', () => {
        clearTimeout(timer);
        controller?.abort();
        results.replaceChildren();
        const q = search.value.trim();

        if (!q) {
            status.textContent = 'Nhập từ khóa để bắt đầu.';
            return;
        }

        status.textContent = 'Đang tìm...';
        timer = setTimeout(async () => {
            controller = new AbortController();
            try {
                const response = await fetch(search.dataset.url + '?q=' + encodeURIComponent(q), {
                    signal: controller.signal
                });
                if (!response.ok)
                    throw Error('HTTP');

                const items = await response.json();
                status.textContent = items.length
                    ? `${items.length} kết quả (tối đa 10 mỗi loại)`
                    : 'Không tìm thấy.';

                for (const item of items) {
                    const a = document.createElement('a');
                    a.className = 'search-result';
                    a.href = item.url;
                    const name = document.createElement('strong'),
                        type = document.createElement('small');
                    name.textContent = item.name;
                    type.textContent = item.type;
                    a.append(name, type);
                    results.append(a);
                }
            } catch (e) {
                if (e.name !== 'AbortError')
                    status.textContent = 'Không thể tìm kiếm. Hãy đăng nhập lại hoặc thử lại.';
            }
        }, 250);
    });
}
