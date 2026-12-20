/**
* Template Name: BizLand
* Updated: Sep 18 2023 with Bootstrap v5.3.2
* Template URL: https://bootstrapmade.com/bizland-bootstrap-business-template/
* Author: BootstrapMade.com
* License: https://bootstrapmade.com/license/
*/
(function () {
    "use strict";

    /**
     * Easy selector helper function
     */
    const select = (el, all = false) => {
        el = el.trim()
        if (all) {
            return [...document.querySelectorAll(el)]
        } else {
            return document.querySelector(el)
        }
    }

    /**
     * Easy event listener function
     */
    const on = (type, el, listener, all = false) => {
        let selectEl = select(el, all)
        if (selectEl) {
            if (all) {
                selectEl.forEach(e => e.addEventListener(type, listener))
            } else {
                selectEl.addEventListener(type, listener)
            }
        }
    }

    /**
     * Easy on scroll event listener 
     */
    const onscroll = (el, listener) => {
        el.addEventListener('scroll', listener)
    }

    /**
     * Navbar links active state on scroll
     */
    let navbarlinks = select('#navbar .scrollto', true)
    const navbarlinksActive = () => {
        let position = window.scrollY + 200
        navbarlinks.forEach(navbarlink => {
            if (!navbarlink.hash) return
            let section = select(navbarlink.hash)
            if (!section) return
            if (position >= section.offsetTop && position <= (section.offsetTop + section.offsetHeight)) {
                navbarlink.classList.add('active')
            } else {
                navbarlink.classList.remove('active')
            }
        })
    }
    window.addEventListener('load', navbarlinksActive)
    onscroll(document, navbarlinksActive)

    /**
     * Scrolls to an element with header offset
     */
    const scrollto = (el) => {
        let header = select('#header')
        let offset = header.offsetHeight

        if (!header.classList.contains('header-scrolled')) {
            offset -= 16
        }

        let panel = select(el).closest('.accordion-collapse')
        if (panel) {
            // unlike the sections, it has no top padding to hide under the header; leave room for the panel title too
            offset += 32 + panel.previousElementSibling.offsetHeight
        }

        const scroll = () => {
            // add up the parents too: the target may be inside a positioned element
            let elementPos = 0
            for (let node = select(el); node; node = node.offsetParent) {
                elementPos += node.offsetTop
            }

            window.scrollTo({
                top: elementPos - offset,
                behavior: 'smooth'
            })
        }

        // a target inside a closed accordion panel: open the panel first
        if (panel && !panel.classList.contains('show')) {
            panel.addEventListener('shown.bs.collapse', scroll, { once: true })
            bootstrap.Collapse.getOrCreateInstance(panel).show()
        } else {
            scroll()
        }
    }

    /**
     * Header fixed top on scroll
     */
    let selectHeader = select('#header')
    if (selectHeader) {
        let headerOffset = selectHeader.offsetTop
        let nextElement = selectHeader.nextElementSibling
        const headerFixed = () => {
            if ((headerOffset - window.scrollY) <= 0) {
                selectHeader.classList.add('fixed-top')
                nextElement.classList.add('scrolled-offset')
            } else {
                selectHeader.classList.remove('fixed-top')
                nextElement.classList.remove('scrolled-offset')
            }
        }
        window.addEventListener('load', headerFixed)
        onscroll(document, headerFixed)
    }

    /**
     * Back to top button
     */
    let backtotop = select('.back-to-top')
    if (backtotop) {
        const toggleBacktotop = () => {
            if (window.scrollY > 100) {
                backtotop.classList.add('active')
            } else {
                backtotop.classList.remove('active')
            }
        }
        window.addEventListener('load', toggleBacktotop)
        onscroll(document, toggleBacktotop)
    }

    /**
     * Mobile nav toggle
     */
    on('click', '.mobile-nav-toggle', function (e) {
        select('#navbar').classList.toggle('navbar-mobile')
        this.classList.toggle('bi-list')
        this.classList.toggle('bi-x')
    })

    /**
     * Mobile nav dropdowns activate
     */
    on('click', '.navbar .dropdown > a', function (e) {
        if (select('#navbar').classList.contains('navbar-mobile')) {
            e.preventDefault()
            this.nextElementSibling.classList.toggle('dropdown-active')
        }
    }, true)

    /**
     * Scrool with ofset on links with a class name .scrollto
     */
    on('click', '.scrollto', function (e) {
        if (select(this.hash)) {
            e.preventDefault()

            let navbar = select('#navbar')
            if (navbar.classList.contains('navbar-mobile')) {
                navbar.classList.remove('navbar-mobile')
                let navbarToggle = select('.mobile-nav-toggle')
                navbarToggle.classList.toggle('bi-list')
                navbarToggle.classList.toggle('bi-x')
            }
            scrollto(this.hash)
        }
    }, true)

    /**
     * Scroll with ofset on page load with hash links in the url,
     * and when only the hash changes (a link pasted while the page is open)
     */
    const scrollToHash = () => {
        if (window.location.hash) {
            if (select(window.location.hash)) {
                scrollto(window.location.hash)
            }
        }
    }

    window.addEventListener('load', scrollToHash);
    window.addEventListener('hashchange', scrollToHash);

    /**
     * Preloader
     */
    let preloader = select('#preloader');
    if (preloader) {
        window.addEventListener('load', () => {
            preloader.hidden = true;
        });
    }

    /**
     * Initiate glightbox
     */
    const glightbox = GLightbox({
        selector: '.glightbox'
    });

    /**
     * Skills animation
     */
    let skilsContent = select('.skills-content');
    if (skilsContent) {
        new Waypoint({
            element: skilsContent,
            offset: '80%',
            handler: function (direction) {
                let progress = select('.progress .progress-bar', true);
                progress.forEach((el) => {
                    el.style.width = el.getAttribute('aria-valuenow') + '%'
                });
            }
        })
    }

    /**
     * Testimonials slider
     */
    new Swiper('.testimonials-slider', {
        speed: 600,
        loop: true,
        autoplay: {
            delay: 5000,
            disableOnInteraction: true
        },
        slidesPerView: 'auto',
        pagination: {
            el: '.swiper-pagination',
            type: 'bullets',
            clickable: true
        }
    });

    /**
     * Archive of issues: year filter and pages
     *
     * All published issues are rendered newest first. Only one page of them is
     * visible at a time: page 0 holds the latest issues of the selected year (or
     * of all years). The first dot is the latest page, the next dots go back to
     * older issues.
     */
    window.addEventListener('load', () => {
        let portfolioContainer = select('.portfolio-container');
        if (!portfolioContainer) {
            return;
        }

        const pageSize = parseInt(portfolioContainer.dataset.pageSize, 10) || 6;
        const portfolioItems = select('.portfolio-container .portfolio-item', true);
        const portfolioFilters = select('#portfolio-flters li', true);
        const portfolioPager = select('#portfolio-pager');

        let currentYear = '*';

        // marks the issues of the given page as visible and redraws the dots
        const selectPage = (page) => {
            const matching = portfolioItems.filter(item => currentYear === '*' || item.dataset.year === currentYear);
            const pageCount = Math.ceil(matching.length / pageSize);

            portfolioItems.forEach(item => item.classList.remove('archive-visible'));
            matching.slice(page * pageSize, (page + 1) * pageSize)
                .forEach(item => item.classList.add('archive-visible'));

            portfolioPager.innerHTML = '';
            portfolioPager.classList.toggle('d-none', pageCount < 2);

            for (let p = 0; p < pageCount; p++) {
                // a page is newest first, so its label reads from its last issue to its first
                const pageItems = matching.slice(p * pageSize, (p + 1) * pageSize);
                const label = pageItems.length > 1
                    ? `${pageItems[pageItems.length - 1].dataset.label} – ${pageItems[0].dataset.label}`
                    : pageItems[0].dataset.label;

                const dot = document.createElement('button');
                dot.type = 'button';
                dot.className = 'portfolio-pager-dot';
                dot.title = label;
                dot.setAttribute('aria-label', label);
                if (p === page) {
                    dot.classList.add('active');
                    dot.setAttribute('aria-current', 'true');
                }
                dot.addEventListener('click', () => showPage(p));
                portfolioPager.appendChild(dot);
            }
        };

        selectPage(0);

        let portfolioIsotope = new Isotope(portfolioContainer, {
            itemSelector: '.portfolio-item',
            filter: '.archive-visible'
        });

        portfolioIsotope.on('arrangeComplete', function () {
            AOS.refresh()
        });

        // covers past the first page load lazily, when their page is shown
        select('.portfolio-container img', true).forEach(img => {
            img.addEventListener('load', () => portfolioIsotope.layout());
        });

        const showPage = (page) => {
            selectPage(page);
            portfolioIsotope.arrange();
        };

        portfolioFilters.forEach(filter => filter.addEventListener('click', function (e) {
            e.preventDefault();
            portfolioFilters.forEach(el => el.classList.remove('filter-active'));
            this.classList.add('filter-active');

            currentYear = this.dataset.year;
            showPage(0);
        }));
    });

    /**
     * Initiate portfolio lightbox 
     */
    const portfolioLightbox = GLightbox({
        selector: '.portfolio-lightbox'
    });

    /**
     * Portfolio details slider
     */
    new Swiper('.portfolio-details-slider', {
        speed: 800,
        loop: true,
        pagination: {
            el: '.swiper-pagination',
            type: 'bullets',
            clickable: true
        }
    }).autoplay.stop();

    /**
     * Animation on scroll
     */
    window.addEventListener('load', () => {
        AOS.init({
            duration: 1000,
            easing: 'ease-in-out',
            once: true,
            mirror: false
        })
    });

    /**
     * Initiate Pure Counter 
     */
    new PureCounter();

})()