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
using System.Collections.Generic;

namespace Saraff.Tiff.Automaton {

    /// <summary>
    /// Base class for automaton contexts.
    /// </summary>
    /// <typeparam name="T">The automaton interface.</typeparam>
    internal abstract class AutomatonBase<T> where T:class {
        private readonly Dictionary<Type,Dictionary<string,T>> _edges=new Dictionary<Type,Dictionary<string,T>>();
        private readonly Dictionary<Type,T> _states=new Dictionary<Type,T>();

        /// <summary>
        /// Adds a transition.
        /// </summary>
        /// <param name="sourceType">The source state type.</param>
        /// <param name="name">The event name.</param>
        /// <param name="target">The target state instance.</param>
        internal void AddEdge(Type sourceType,string name,T target) {
            if(!this._edges.TryGetValue(sourceType,out var edges)) {
                edges=new Dictionary<string,T>();
                this._edges.Add(sourceType,edges);
            }
            edges[name]=target;
        }

        /// <summary>
        /// Gets or creates a state instance.
        /// </summary>
        /// <typeparam name="TResult">The state type.</typeparam>
        /// <returns>The state instance.</returns>
        protected TResult GetState<TResult>() where TResult:StateBase<T>,T {
            if(!this._states.TryGetValue(typeof(TResult),out var state)) {
                state=this._CreateState<TResult>();
                this._states.Add(typeof(TResult),state);
            }
            return state as TResult??throw new InvalidOperationException($"The state instance of type {typeof(TResult)} is invalid.");
        }

        private TResult _CreateState<TResult>() where TResult:StateBase<T>,T {
            var result=Activator.CreateInstance(typeof(TResult)) as TResult??throw new InvalidOperationException($"Cannot create state {typeof(TResult)}.");
            result.Automaton=this;
            result.StateChanged+=this._EventHandler;
            return result;
        }

        private void _EventHandler(object? sender,AutomatonEventArgs e) {
            if(!this._edges.TryGetValue(this.Current.GetType(),out var edges)||!edges.TryGetValue(e.Name,out var target)) {
                throw new InvalidOperationException($"No automaton transition '{e.Name}' from state {this.Current.GetType()}.");
            }
            this.Current=target;
        }

        /// <summary>
        /// Gets the current state.
        /// </summary>
        public T Current { get; internal protected set; }=null!;
    }

    /// <summary>
    /// Automaton event arguments.
    /// </summary>
    internal class AutomatonEventArgs:EventArgs {

        /// <summary>
        /// Initializes a new instance of the <see cref="AutomatonEventArgs"/> class.
        /// </summary>
        /// <param name="name">The event name.</param>
        public AutomatonEventArgs(string name) {
            this.Name=name;
        }

        /// <summary>
        /// Gets the event name.
        /// </summary>
        public string Name { get; }
    }
}
