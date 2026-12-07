// Outils du mode cuisine : garder l'écran allumé et signaler la fin d'une minuterie.
window.modeCuisine = (function () {
    var verrou = null;
    var actif = false;

    async function demanderVerrou() {
        if (!('wakeLock' in navigator)) return false;
        try {
            verrou = await navigator.wakeLock.request('screen');
            return true;
        } catch (e) {
            return false;
        }
    }

    // Le navigateur libère le verrou quand l'onglet est masqué : on le reprend au retour.
    document.addEventListener('visibilitychange', function () {
        if (actif && document.visibilityState === 'visible') demanderVerrou();
    });

    return {
        activerEcranAllume: async function () {
            actif = true;
            return await demanderVerrou();
        },
        desactiverEcranAllume: async function () {
            actif = false;
            if (verrou) {
                try { await verrou.release(); } catch (e) { }
                verrou = null;
            }
        },
        sonner: function () {
            try {
                var Contexte = window.AudioContext || window.webkitAudioContext;
                var audio = new Contexte();
                [0, 0.4, 0.8].forEach(function (decalage) {
                    var oscillateur = audio.createOscillator();
                    var volume = audio.createGain();
                    oscillateur.frequency.value = 880;
                    volume.gain.value = 0.3;
                    oscillateur.connect(volume);
                    volume.connect(audio.destination);
                    oscillateur.start(audio.currentTime + decalage);
                    oscillateur.stop(audio.currentTime + decalage + 0.25);
                });
            } catch (e) { }
            if (navigator.vibrate) navigator.vibrate([300, 150, 300, 150, 300]);
        }
    };
})();
