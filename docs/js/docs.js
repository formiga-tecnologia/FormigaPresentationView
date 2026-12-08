(function () {
    function syncActiveTopic() {
        var topics = document.querySelectorAll('.doc_topic');
        if (!topics.length) {
            return;
        }

        var hash = window.location.hash ? window.location.hash.substring(1) : '';
        var matched = hash ? document.getElementById(hash) : null;

        if (!matched || !matched.classList.contains('doc_topic')) {
            var firstId = topics[0].id;
            if (firstId) {
                window.location.replace('#' + firstId);
                hash = firstId;
            }
        }

        var navLinks = document.querySelectorAll('.doc_topics_nav a[href^="#"]');
        navLinks.forEach(function (link) {
            var targetId = link.getAttribute('href').substring(1);
            if (targetId === hash) {
                link.classList.add('active_topic');
            } else {
                link.classList.remove('active_topic');
            }
        });
    }

    window.addEventListener('DOMContentLoaded', syncActiveTopic);
    window.addEventListener('hashchange', syncActiveTopic);
})();
