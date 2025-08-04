using DataAccess;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace Business
{
    public class BaseService<TEntity> where TEntity : class, new()
    {
        protected BaseModel<TEntity> _BaseModel;

        public BaseService(BaseModel<TEntity> baseModel)
        {
            _BaseModel = baseModel;
        }

        #region Repository

        /// <summary>
        /// Queries all entities
        /// </summary>
        public virtual IQueryable<TEntity> GetAll()
        {
            return _BaseModel.GetAll;
        }

        /// <summary>
        /// Gets an entity by its ID asynchronously
        /// </summary>
        public virtual TEntity GetById(object id)
        {
            return _BaseModel.FindById(id);
        }

        /// <summary>
        /// Creates a new entity (Saves)
        /// </summary>
        /// <param name="entity">The entity to create</param>
        /// <returns>The created entity</returns>
        public virtual TEntity Create(TEntity entity)
        {

            return _BaseModel.Create(entity);
        }


        /// <summary>
        /// Updates an entity (Saves)
        /// </summary>
        /// <param name="editedEntity">Edited entity</param>
        /// <param name="originalEntity">Original unmodified entity</param>
        /// <param name="changed">Indicates if the entity was modified</param>
        /// <returns>The updated entity</returns>
        public virtual TEntity Update(object id, TEntity editedEntity, out bool changed)
        {
            TEntity originalEntity = _BaseModel.FindById(id);
            return _BaseModel.Update(editedEntity, originalEntity, out changed);
        }


        /// <summary>
        /// Deletes an entity (Saves)
        /// </summary>
        /// <param name="entity">The entity to delete</param>
        /// <returns>The deleted entity</returns>
        public virtual TEntity Delete(TEntity entity)
        {
            return _BaseModel.Delete(entity);
        }

        /// <summary>
        /// Saves all changes
        /// </summary>
        public virtual void SaveChanges()
        {
            _BaseModel.SaveChanges();
        }
        #endregion


    }
}
