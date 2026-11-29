<script def>
{
  "widget": {
    "family": "1x1"
  }
}
</script>

<script setup>
export default {
  data: {
    time: '--:--',
    date: 'Waiting for runtime',
  },

  refresh() {
    const now = new Date();
    this.setData({
      time: now.toLocaleTimeString(),
      date: now.toLocaleDateString(),
    });
  },

  onCreate() {
    this.refresh();
  },

  onAttach() {
    this.refresh();
    this.timer = setInterval(() => this.refresh(), 1000);
  },

  onDetach() {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  },

  onDestroy() {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  },
};
</script>

<widget>
  <view class="clock" bindtap="refresh">
    <text class="time">{{time}}</text>
    <text class="date">{{date}}</text>
  </view>
</widget>

<style>
.clock {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  background-color: #101820;
  color: #ffffff;
}
.time {
  font-size: 42rpx;
  font-weight: bold;
}
.date {
  margin-top: 8rpx;
  font-size: 18rpx;
}
</style>
