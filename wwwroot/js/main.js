(function () {
    "use strict";

    /**
     * Apply .scrolled class to the body as the page is scrolled down
     */
    function toggleScrolled() {
        const selectBody = document.querySelector('body');
        const selectHeader = document.querySelector('#header');
        if (!selectHeader) return; // Prevent errors if #header doesn't exist
        if (!selectHeader.classList.contains('scroll-up-sticky') &&
            !selectHeader.classList.contains('sticky-top') &&
            !selectHeader.classList.contains('fixed-top')) return;
        window.scrollY > 100 ? selectBody.classList.add('scrolled') : selectBody.classList.remove('scrolled');
    }

    document.addEventListener('scroll', toggleScrolled);
    window.addEventListener('load', toggleScrolled);

    /**
     * Mobile nav toggle
     */
    const mobileNavToggleBtn = document.querySelector('.mobile-nav-toggle');
    function mobileNavToogle() {
        const body = document.querySelector('body');
        if (!mobileNavToggleBtn || !body) return; // Prevent errors
        body.classList.toggle('mobile-nav-active');
        mobileNavToggleBtn.classList.toggle('bi-list');
        mobileNavToggleBtn.classList.toggle('bi-x');
    }

    if (mobileNavToggleBtn) {
        mobileNavToggleBtn.addEventListener('click', mobileNavToogle);
    }

    /**
     * Hide mobile nav on same-page/hash links
     */
    const navLinks = document.querySelectorAll('#navmenu a');
    if (navLinks) {
        navLinks.forEach(navmenu => {
            navmenu.addEventListener('click', () => {
                // Dropdown toggles should open their menu without closing the mobile nav
                if (navmenu.classList.contains('dropdown-toggle') ||
                    navmenu.hasAttribute('data-bs-toggle') ||
                    navmenu.getAttribute('href') === '#') {
                    return;
                }
                if (document.querySelector('.mobile-nav-active')) {
                    mobileNavToogle();
                }
            });
        });
    }

    /**
     * Toggle mobile nav dropdowns
     */
    const dropdowns = document.querySelectorAll('.navmenu .toggle-dropdown');
    if (dropdowns) {
        dropdowns.forEach(navmenu => {
            navmenu.addEventListener('click', function (e) {
                e.preventDefault();
                if (!this.parentNode || !this.parentNode.nextElementSibling) return; // Prevent errors
                this.parentNode.classList.toggle('active');
                this.parentNode.nextElementSibling.classList.toggle('dropdown-active');
                e.stopImmediatePropagation();
            });
        });
    }

    /**
     * Preloader
     */
    const preloader = document.querySelector('#preloader');
    if (preloader) {
        const removePreloader = () => {
            if (preloader.parentNode) preloader.remove();
        };
        // Remove as soon as DOM is ready, and again on full load, so a slow or
        // failing image can never leave the overlay covering the whole page.
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', removePreloader);
        } else {
            removePreloader();
        }
        window.addEventListener('load', removePreloader);
        setTimeout(removePreloader, 1500);
    }

    /**
     * Scroll top button
     */
    const scrollTop = document.querySelector('.scroll-top');
    if (scrollTop) {
        function toggleScrollTop() {
            window.scrollY > 100 ? scrollTop.classList.add('active') : scrollTop.classList.remove('active');
        }
        scrollTop.addEventListener('click', (e) => {
            e.preventDefault();
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });
        window.addEventListener('load', toggleScrollTop);
        document.addEventListener('scroll', toggleScrollTop);
    }

    /**
     * Animation on scroll function and init
     */
    function aosInit() {
        if (typeof AOS !== 'undefined') {
            try {
                AOS.refresh(); // Refresh to include new elements
                AOS.init({
                    duration: 600,
                    easing: 'ease-in-out',
                    once: true,
                    mirror: false
                });
            } catch (error) {
                console.error('AOS Initialization error:', error);
            }
        }
    }
    window.addEventListener('load', aosInit);

    /**
     * Auto generate the carousel indicators
     */
    const carousels = document.querySelectorAll('.carousel-indicators');
    if (carousels.length > 0) {
        carousels.forEach((carouselIndicator) => {
            const carouselItems = carouselIndicator.closest('.carousel')?.querySelectorAll('.carousel-item');
            if (carouselItems) {
                carouselItems.forEach((carouselItem, index) => {
                    if (index === 0) {
                        carouselIndicator.innerHTML += `<li data-bs-target="#${carouselIndicator.closest('.carousel').id}" data-bs-slide-to="${index}" class="active"></li>`;
                    } else {
                        carouselIndicator.innerHTML += `<li data-bs-target="#${carouselIndicator.closest('.carousel').id}" data-bs-slide-to="${index}"></li>`;
                    }
                });
            }
        });
    }

    /**
     * Initiate glightbox
     */
    try {
        if (typeof GLightbox !== 'undefined') {
            const glightbox = GLightbox({
                selector: '.glightbox'
            });
        }
    } catch (error) {
        console.error('GLightbox error:', error);
    }

    /**
     * Initiate Pure Counter
     */
    try {
        if (typeof PureCounter !== 'undefined') {
            new PureCounter();
        }
    } catch (error) {
        console.error('PureCounter error:', error);
    }

    /**
     * Init swiper sliders
     */
    function initSwiper() {
        const swipers = document.querySelectorAll(".init-swiper");
        if (swipers.length > 0) {
            swipers.forEach(function (swiperElement) {
                const configElement = swiperElement.querySelector(".swiper-config");
                if (!configElement) return; // Prevent errors if config is missing
                let config = JSON.parse(configElement.innerHTML.trim());
                new Swiper(swiperElement, config);
            });
        }
    }
    window.addEventListener("load", initSwiper);

    /**
     * Frequently Asked Questions Toggle
     */
    const faqItems = document.querySelectorAll('.faq-item h3, .faq-item .faq-toggle');
    if (faqItems) {
        faqItems.forEach((faqItem) => {
            faqItem.addEventListener('click', () => {
                if (!faqItem.parentNode) return; // Prevent errors
                faqItem.parentNode.classList.toggle('faq-active');
            });
        });
    }

    /**
     * Correct scrolling position upon page load for URLs containing hash links.
     */
    window.addEventListener('load', function (e) {
        if (window.location.hash) {
            const section = document.querySelector(window.location.hash);
            if (section) {
                setTimeout(() => {
                    const scrollMarginTop = getComputedStyle(section).scrollMarginTop;
                    window.scrollTo({
                        top: section.offsetTop - parseInt(scrollMarginTop),
                        behavior: 'smooth'
                    });
                }, 100);
            }
        }
    });

    /**
     * Navmenu Scrollspy
     */
    const navmenuLinks = document.querySelectorAll('.navmenu a');
    function navmenuScrollspy() {
        navmenuLinks.forEach(navmenuLink => {
            if (!navmenuLink.hash) return;
            const section = document.querySelector(navmenuLink.hash);
            if (!section) return;
            const position = window.scrollY + 200;
            if (position >= section.offsetTop && position <= (section.offsetTop + section.offsetHeight)) {
                document.querySelectorAll('.navmenu a.active').forEach(link => link.classList.remove('active'));
                navmenuLink.classList.add('active');
            } else {
                navmenuLink.classList.remove('active');
            }
        });
    }
    window.addEventListener('load', navmenuScrollspy);
    document.addEventListener('scroll', navmenuScrollspy);

})();
