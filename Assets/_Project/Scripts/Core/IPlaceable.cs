using UnityEngine;
using System.Collections;

namespace ReefBuilder
{
    public interface IPlaceable {

        int getCost();
        Sprite getIcon();
        void setPlaced(bool place);
    	bool canPlaceOnSand ();


    }
}
