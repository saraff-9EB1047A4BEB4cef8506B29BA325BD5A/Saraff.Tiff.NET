/* Этот файл является частью библиотеки Saraff.Tiff.NET
 * © SARAFF SOFTWARE (Кирножицкий Андрей), 2014.
 * Saraff.Tiff.NET - свободная программа: вы можете перераспространять ее и/или
 * изменять ее на условиях Меньшей Стандартной общественной лицензии GNU в том виде,
 * в каком она была опубликована Фондом свободного программного обеспечения;
 * либо версии 3 лицензии, либо (по вашему выбору) любой более поздней
 * версии.
 * Saraff.Tiff.NET распространяется в надежде, что она будет полезной,
 * но БЕЗО ВСЯКИХ ГАРАНТИЙ; даже без неявной гарантии ТОВАРНОГО ВИДА
 * или ПРИГОДНОСТИ ДЛЯ ОПРЕДЕЛЕННЫХ ЦЕЛЕЙ. Подробнее см. в Меньшей Стандартной
 * общественной лицензии GNU.
 * Вы должны были получить копию Меньшей Стандартной общественной лицензии GNU
 * вместе с этой программой. Если это не так, см.
 * <http://www.gnu.org/licenses/>.)
 *
 * This file is part of Saraff.Tiff.NET.
 * © SARAFF SOFTWARE (Kirnazhytski Andrei), 2014.
 * Saraff.Tiff.NET is free software: you can redistribute it and/or modify
 * it under the terms of the GNU Lesser General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 * Saraff.Tiff.NET is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU Lesser General Public License for more details.
 * You should have received a copy of the GNU Lesser General Public License
 * along with Saraff.Tiff.NET. If not, see <http://www.gnu.org/licenses/>.
 *
 * PLEASE SEND EMAIL TO:  tiff@saraff.ru.
 */
using System;

namespace Saraff.Tiff.Automaton {

    /// <summary>
    /// Base class for automaton states.
    /// </summary>
    /// <typeparam name="T">The automaton interface.</typeparam>
    internal abstract class StateBase<T> where T:class {

        /// <summary>
        /// Adds a transition.
        /// </summary>
        /// <param name="eventName">The event name.</param>
        /// <param name="target">The target state instance.</param>
        internal void AddEdge(string eventName,T target) {
            this.Automaton.AddEdge(this.GetType(),eventName,target);
        }

        /// <summary>
        /// Fires a state change event.
        /// </summary>
        /// <param name="eventName">The event name.</param>
        protected void FireEvent(string eventName) {
            this.OnStateChanged(new AutomatonEventArgs(eventName));
        }

        /// <summary>
        /// Raises the state changed event.
        /// </summary>
        /// <param name="e">The event arguments.</param>
        protected virtual void OnStateChanged(AutomatonEventArgs e) {
            this.StateChanged?.Invoke(this,e);
        }

        /// <summary>
        /// Gets or sets the automaton context.
        /// </summary>
        internal AutomatonBase<T> Automaton { get; set; }=null!;

        /// <summary>
        /// Occurs when the state changes.
        /// </summary>
        internal event EventHandler<AutomatonEventArgs>? StateChanged;
    }
}
