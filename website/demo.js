const desk = document.querySelector('.desk')
const panel = document.querySelector('.panel')
const slider = document.querySelector('#shade')
const output = document.querySelector('output')
const again = document.querySelector('.again')
const caption = document.querySelector('.caption')
const initial = caption.textContent

function update() {
  desk.style.setProperty('--dim', slider.value / 100)
  output.value = slider.value + '%'
  slider.setAttribute('aria-valuetext', output.value)
}
function restore() {
  desk.style.setProperty('--dim', 0)
  panel.hidden = true
  again.hidden = false
  caption.textContent = 'Preview restored. Both screens are clear.'
  again.focus({preventScroll:true})
}
slider.addEventListener('input', update)
document.querySelector('.restore').addEventListener('click', restore)
document.querySelector('.exit').addEventListener('click', restore)
again.addEventListener('click', () => {
  panel.hidden = false
  again.hidden = true
  caption.textContent = initial
  update()
  slider.focus({preventScroll:true})
})
update()
if ('IntersectionObserver' in window) {
  const reveal = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue
      entry.target.classList.add('reveal')
      reveal.unobserve(entry.target)
    }
  })
  document.querySelectorAll('.demohead > *, .desk, .guide h2, li, .faq h2, details, .end strong').forEach(el => reveal.observe(el))
}
