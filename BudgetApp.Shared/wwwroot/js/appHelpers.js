window.budgetApp = {
    applyTheme: function (mode) {
        const root = document.documentElement;
        if (mode === 'dark' || mode === 'light') {
            root.setAttribute('data-theme', mode);
        } else {
            root.removeAttribute('data-theme');
        }
    },
    downloadFile: function (filename, content, mimeType) {
        const blob = new Blob([content], { type: mimeType || 'application/json' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    getPwaStatus: function () {
        const isStandalone = window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;
        const ua = window.navigator.userAgent || '';
        const isIos = /iPad|iPhone|iPod/.test(ua) && !window.MSStream;
        const isSafari = /Safari/.test(ua) && !/CriOS|FxiOS|EdgiOS/.test(ua);
        return {
            canInstall: Boolean(window.__pwaInstallPrompt) && !isStandalone,
            showIosInstallHint: isIos && isSafari && !isStandalone && !localStorage.getItem('budgetapp_ios_hint_dismissed'),
            updateAvailable: Boolean(window.__pwaUpdateAvailable)
        };
    },
    dismissIosHint: function () {
        localStorage.setItem('budgetapp_ios_hint_dismissed', '1');
    },
    triggerInstall: async function () {
        const promptEvent = window.__pwaInstallPrompt;
        if (!promptEvent) return false;
        promptEvent.prompt();
        const choice = await promptEvent.userChoice;
        window.__pwaInstallPrompt = null;
        return choice && choice.outcome === 'accepted';
    },
    reloadApp: function () {
        if (window.__pwaWaitingWorker) {
            window.__pwaWaitingWorker.postMessage({ type: 'SKIP_WAITING' });
        }
        window.location.reload();
    }
};
