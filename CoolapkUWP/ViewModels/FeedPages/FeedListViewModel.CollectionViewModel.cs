using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedListViewModel
    {
        internal class CollectionViewModel : FeedListViewModel
        {
            internal CollectionViewModel(string id) : base(id, FeedListType.CollectionPageList) { }

            public override async Task Refresh(bool reset = false)
            {
                if (Detail == null || reset)
                {
                    Detail = await GetDetail();
                    Title = (Detail as CollectionDetail)?.Title;
                }
                if (ItemSource == null)
                {
                    ApiResult<List<CollectionContentsDto>> contentsResult = await AppServices.Discovery.GetCollectionContentsAsync(ID, 1);
                    if (contentsResult.IsSuccess)
                    {
                        List<CollectionContentsDto> contents = contentsResult.Data;
                        foreach (CollectionContentsDto item in contents ?? new List<CollectionContentsDto>())
                        {
                            if (item.EntityTemplate == "selectorLinkCard" && item.Entities != null)
                            {
                                List<FeedTabItem> ItemSource = new List<FeedTabItem>();
                                foreach (SelectorEntityDto entity in item.Entities)
                                {
                                    if (!string.IsNullOrEmpty(entity.Url))
                                    {
                                        FeedListItemSource tab = new FeedListItemSource(ID, new CoolapkListProvider(
                                            (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.DataList(
                                                UriHelper.EncodeDataListUrl(entity.Url),
                                                $"&page={p}" + UriHelper.GetOptionalArg("firstItem", firstItem) + UriHelper.GetOptionalArg("lastItem", lastItem)),
                                            GetEntities,
                                            "id"));
                                        FeedTabItem headerItem = new FeedTabItem { ItemSource = tab };
                                        if (!string.IsNullOrEmpty(entity.Title))
                                        {
                                            headerItem.Header = entity.Title;
                                        }
                                        ItemSource.Add(headerItem);
                                    }
                                }
                                this.ItemSource = ItemSource;
                                return;
                            }
                        }
                        if (ItemSource == null)
                        {
                            List<FeedTabItem> ItemSource = new List<FeedTabItem>();
                            AddTab(ItemSource, Detail is CollectionDetail CollectionDetail && CollectionDetail.ItemNum > 0 ? $"全部({CollectionDetail.ItemNum})" : "全部", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.CollectionContents(ID, p, firstItem, lastItem));
                            this.ItemSource = ItemSource;
                        }
                    }
                }
            }

            public override Task<FeedListDetailBase> GetDetail() => GetDetailAsync(CoolapkEndpoints.Discovery.CollectionDetail(ID), CollectionDetail.FromJson);
        }
    }
}
