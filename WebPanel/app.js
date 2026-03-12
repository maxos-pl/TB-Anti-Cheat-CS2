// TB Anti-Cheat Web Panel - JavaScript

let authToken = null;
let currentTab = 'dashboard';
let refreshInterval = null;

// Инициализация
document.addEventListener('DOMContentLoaded', () => {
    checkAuth();
    setupNavigation();
    setupPasswordInput();
});

// Проверка авторизации
function checkAuth() {
    const stored = localStorage.getItem('tbac_auth');
    if (stored) {
        authToken = stored;
        showMainContent();
    } else {
        showLoginModal();
    }
}

// Показать модальное окно входа
function showLoginModal() {
    document.getElementById('loginModal').classList.remove('hidden');
    document.getElementById('mainContent').classList.add('hidden');
}

// Показать основной контент
function showMainContent() {
    document.getElementById('loginModal').classList.add('hidden');
    document.getElementById('mainContent').classList.remove('hidden');
    loadDashboard();
    startAutoRefresh();
}

// Вход
async function login() {
    const password = document.getElementById('passwordInput').value;
    const errorEl = document.getElementById('loginError');

    try {
        const response = await fetch('/api/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ password })
        });

        const data = await response.json();

        if (data.success) {
            authToken = data.token;
            localStorage.setItem('tbac_auth', authToken);
            errorEl.textContent = '';
            showMainContent();
        } else {
            errorEl.textContent = 'Неверный пароль';
        }
    } catch (e) {
        errorEl.textContent = 'Ошибка подключения: ' + e.message;
    }
}

// Выход
function logout() {
    authToken = null;
    localStorage.removeItem('tbac_auth');
    stopAutoRefresh();
    showLoginModal();
    document.getElementById('passwordInput').value = '';
}

// Обработка Enter в поле пароля
function setupPasswordInput() {
    document.getElementById('passwordInput').addEventListener('keypress', (e) => {
        if (e.key === 'Enter') login();
    });
}

// Навигация
function setupNavigation() {
    document.querySelectorAll('.nav-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            const tab = btn.dataset.tab;
            switchTab(tab);
        });
    });
}

// Переключение вкладки
function switchTab(tab) {
    currentTab = tab;

    // Обновляем кнопки
    document.querySelectorAll('.nav-btn').forEach(btn => {
        btn.classList.toggle('active', btn.dataset.tab === tab);
    });

    // Обновляем контент
    document.querySelectorAll('.tab-content').forEach(content => {
        content.classList.toggle('active', content.id === tab);
    });

    // Загружаем данные для вкладки
    switch (tab) {
        case 'dashboard': loadDashboard(); break;
        case 'players': loadPlayers(); break;
        case 'detections': loadStats(); break;
        case 'bans': loadBans(); break;
        case 'modules': loadModules(); break;
        case 'settings': loadSettings(); break;
    }
}

// Автообновление
function startAutoRefresh() {
    refreshInterval = setInterval(() => {
        if (currentTab === 'dashboard') loadDashboard();
    }, 5000);
}

function stopAutoRefresh() {
    if (refreshInterval) {
        clearInterval(refreshInterval);
        refreshInterval = null;
    }
}

// Загрузка дашборда
async function loadDashboard() {
    try {
        const [status, stats, bans, modules] = await Promise.all([
            fetchApi('/api/status'),
            fetchApi('/api/stats'),
            fetchApi('/api/bans'),
            fetchApi('/api/modules')
        ]);

        // Обновляем статистики
        document.getElementById('playerCount').textContent = status.playerCount + '/' + status.maxPlayers;
        document.getElementById('mapName').textContent = status.mapName;
        
        const totalDetections = stats.reduce((sum, s) => sum + s.totalDetections, 0);
        document.getElementById('totalDetections').textContent = totalDetections;
        document.getElementById('totalBans').textContent = bans.length;
        document.getElementById('moduleCount').textContent = modules.length;

        // Последние детекции
        renderRecentDetections(stats);
    } catch (e) {
        console.error('Ошибка загрузки дашборда:', e);
    }
}

// Отображение последних детекций
function renderRecentDetections(stats) {
    const container = document.getElementById('recentDetections');
    const suspicious = stats.filter(s => s.totalDetections > 0);

    if (suspicious.length === 0) {
        container.innerHTML = '<p class="empty-message">Нет подозрительных игроков</p>';
        return;
    }

    container.innerHTML = suspicious.slice(0, 5).map(s => `
        <div class="detection-item">
            <div class="player-name">${escapeHtml(s.playerName)}</div>
            <div class="module-name">${s.totalDetections} детекций</div>
            <div class="time">Последняя активность: ${formatTime(s.lastActivity)}</div>
        </div>
    `).join('');
}

// Загрузка игроков
async function loadPlayers() {
    try {
        const players = await fetchApi('/api/players');
        const tbody = document.getElementById('playersTable');

        if (players.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-message">Нет игроков на сервере</td></tr>';
            return;
        }

        tbody.innerHTML = players.map(p => `
            <tr>
                <td>${p.index}</td>
                <td>${escapeHtml(p.name)}</td>
                <td class="steam-id">${p.steamId}</td>
                <td><span class="status-badge ${p.isAlive ? 'alive' : 'dead'}">${p.isAlive ? 'Жив' : 'Мёртв'}</span></td>
                <td><span class="team-badge ${p.team === 3 ? 'ct' : 't'}">${p.team === 3 ? 'CT' : 'T'}</span></td>
                <td>
                    <button class="action-btn watch" onclick="watchPlayer('${p.steamId}')">👁️</button>
                    <button class="action-btn kick" onclick="kickPlayer('${p.name}')">👢</button>
                </td>
            </tr>
        `).join('');
    } catch (e) {
        console.error('Ошибка загрузки игроков:', e);
    }
}

// Загрузка статистики
async function loadStats() {
    try {
        const stats = await fetchApi('/api/stats');
        const tbody = document.getElementById('statsTable');

        if (stats.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-message">Нет данных о детекциях</td></tr>';
            return;
        }

        tbody.innerHTML = stats.map(s => `
            <tr>
                <td>${escapeHtml(s.playerName)}</td>
                <td class="steam-id">${s.steamId}</td>
                <td>${s.totalDetections}</td>
                <td>${formatModuleDetections(s.moduleDetections)}</td>
                <td>${formatTime(s.firstActivity)}</td>
                <td>${formatTime(s.lastActivity)}</td>
            </tr>
        `).join('');
    } catch (e) {
        console.error('Ошибка загрузки статистики:', e);
    }
}

// Загрузка банов
async function loadBans() {
    try {
        const bans = await fetchApi('/api/bans');
        const tbody = document.getElementById('bansTable');

        if (bans.length === 0) {
            tbody.innerHTML = '<tr><td colspan="6" class="empty-message">Нет забаненных игроков</td></tr>';
            return;
        }

        tbody.innerHTML = bans.map(b => `
            <tr>
                <td>${escapeHtml(b.username)}</td>
                <td class="steam-id">${b.steamId}</td>
                <td>${escapeHtml(b.reason)}</td>
                <td>${b.detectedModules || '-'}</td>
                <td>${formatDate(b.banDate)}</td>
                <td>${b.mapName || '-'}</td>
            </tr>
        `).join('');
    } catch (e) {
        console.error('Ошибка загрузки банов:', e);
    }
}

// Загрузка модулей
async function loadModules() {
    try {
        const modules = await fetchApi('/api/modules');
        const container = document.getElementById('modulesList');

        container.innerHTML = modules.map(m => `
            <div class="module-card">
                <h4>
                    ${getModuleIcon(m.name)} ${m.name}
                    <span class="module-status">Активен</span>
                </h4>
                <div class="module-info">
                    <div class="module-info-row">
                        <span class="label">Действие:</span>
                        <span class="value">${formatActionType(m.actionType)}</span>
                    </div>
                    <div class="module-info-row">
                        <span class="label">Discord уведомления:</span>
                        <span class="value">${m.alertDiscord ? '✅ Вкл' : '❌ Выкл'}</span>
                    </div>
                </div>
            </div>
        `).join('');
    } catch (e) {
        console.error('Ошибка загрузки модулей:', e);
    }
}

// Загрузка настроек
async function loadSettings() {
    try {
        const config = await fetchApi('/api/config');
        document.getElementById('settingPort').value = config.port;
        document.getElementById('settingEnabled').checked = config.enabled;
        document.getElementById('settingRequirePassword').checked = config.requirePassword;
    } catch (e) {
        console.error('Ошибка загрузки настроек:', e);
    }
}

// Сохранение настроек
async function saveSettings(event) {
    event.preventDefault();

    const config = {
        port: parseInt(document.getElementById('settingPort').value),
        enabled: document.getElementById('settingEnabled').checked,
        password: document.getElementById('settingPassword').value,
        requirePassword: document.getElementById('settingRequirePassword').checked
    };

    try {
        await fetchApi('/api/config', {
            method: 'POST',
            body: JSON.stringify(config)
        });
        alert('Настройки сохранены!');
    } catch (e) {
        alert('Ошибка сохранения: ' + e.message);
    }
}

// API запрос
async function fetchApi(endpoint, options = {}) {
    const headers = {
        'Content-Type': 'application/json',
        ...options.headers
    };

    if (authToken) {
        headers['Authorization'] = `Bearer ${authToken}`;
    }

    const response = await fetch(endpoint, {
        ...options,
        headers
    });

    if (response.status === 401) {
        logout();
        throw new Error('Unauthorized');
    }

    if (!response.ok) {
        const error = await response.json().catch(() => ({ error: 'Unknown error' }));
        throw new Error(error.error || response.statusText);
    }

    return response.json();
}

// Утилиты

function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

function formatTime(isoString) {
    if (!isoString || isoString === '0001-01-01T00:00:00.0000000') return '-';
    const date = new Date(isoString);
    return date.toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' });
}

function formatDate(isoString) {
    const date = new Date(isoString);
    return date.toLocaleDateString('ru-RU', { 
        day: '2-digit', 
        month: '2-digit', 
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit'
    });
}

function formatModuleDetections(detections) {
    if (!detections || Object.keys(detections).length === 0) return '-';
    return Object.entries(detections)
        .map(([name, count]) => `${name}: ${count}`)
        .join(', ');
}

function formatActionType(type) {
    const types = {
        'None': 'Нет',
        'Log': 'Лог',
        'Kick': 'Кик',
        'Ban': 'Бан'
    };
    return types[type] || type;
}

function getModuleIcon(name) {
    const icons = {
        'Aimbot': '🎯',
        'BunnyHop': '🐰',
        'RapidFire': '🔫',
        'UntrustedAngles': '📐',
        'Triggerbot': '⚡',
        'Wallbang': '🧱',
        'Spinbot': '🌀',
        'NoRecoil': '🎮'
    };
    return icons[name] || '🔧';
}

// Действия с игроками
function watchPlayer(steamId) {
    alert(`Начать запись демо для игрока ${steamId}? (Функция в разработке)`);
}

function kickPlayer(name) {
    if (confirm(`Кикнуть игрока ${name}?`)) {
        alert('Функция кика в разработке');
    }
}
